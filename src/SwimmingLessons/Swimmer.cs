using System;
using GameNetcodeStuff;
using HarmonyLib;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SwimmingLessonsMod
{
    /// <summary>Swimming, for the local player only (each game moves its own player; the others see the result through
    /// the game's own position sync). Runs before the game's PlayerControllerB.Update each frame.
    /// Water (Swimming Lessons; the game's water, a QuicksandTrigger marked isWater, or another mod's water that sets the
    /// player's underwaterCollider the same way):
    /// - deeper than chest height: holding Jump sets the upward speed the game's own Move uses (fallValue), up to where
    ///   your eyes are just above the surface, so the game's drowning (eyes inside the water) stops; without Jump you sink
    ///   slowly. A fall into water is slowed and does no damage.
    /// - speed: the game divides your speed by 2 x hinderedMultiplier in water (about 31%); for this frame the
    ///   multiplier is set so the result is SwimSpeedPercent, and put back right after.
    /// Quicksand (Sand Lessons; a QuicksandTrigger that isn't water): holding Jump stops the sinking (see
    /// <see cref="SandFloat"/>), so the game itself floats you back up and lets you walk out at full speed.
    /// Both: holding Jump while moving into a bank or ledge (or sliding on a steep bank) lets you rise up to
    /// ClimbOutHeight above the surface, so you come out over the edge.</summary>
    [HarmonyPatch(typeof(PlayerControllerB), "Update")]
    internal static class Swimmer
    {
        internal const float DeepEnough = 1.1f;     // water deeper than this at your feet: swimming (about chest high)
        const float EyesAbove = 0.35f;               // floating: eyes this far above the surface
        const float ClimbMinDepth = 0.15f;           // in water, a climb out starts only with the feet this far under
        const float FallBraking = 30f;               // a fall into water loses this much speed a second (m/s per s)
        const float FallSpeedFloor = -20f;           // the lowest uncapped fall speed handed to the game while swimming
        const int GameWaterPercent = 31;              // the game's own speed in water, in percent of walking speed
        const float FeetProbe = 0.2f, ChestProbe = 0.9f;   // heights above the feet where water and sand are looked for
        const float SandProbeRadius = 0.4f;
        const float KneeHeight = 0.4f, ChestHeight = 1.2f, BankReach = 0.45f;   // the two rays that look for a bank ahead

        // what the last frame decided (the game test reads these)
        internal static bool Swimming, Climbing, InWater, InSand, FloatingInSand;
        internal static float Surface, Depth;

#if DEBUG
        internal static bool TestJumpHeld;
        internal static Vector3 TestPush;            // world-space push (m/s) standing in for the move keys
#endif

        static bool changedMultiplier;
        static float savedMultiplier;
        static InputAction jump;
        static readonly Collider[] hits = new Collider[64];
        static float lastV, climbSurface; static int lastFrame = -10, climbFrame = -10;

        static void Prefix(PlayerControllerB __instance)
        {
            changedMultiplier = false;
            var p = __instance;
            if (GameNetworkManager.Instance == null || p != GameNetworkManager.Instance.localPlayerController) return;
            Lessons.Watch();
            Swimming = Climbing = InWater = InSand = FloatingInSand = false;
            if (!Plugin.On) return;
            if (p.isPlayerDead || !p.isPlayerControlled || p.isClimbingLadder || p.inSpecialInteractAnimation
                || p.inAnimationWithEnemy != null || p.isInElevator || p.jetpackControls || p.physicsParent != null
                || p.isTypingChat || p.quickMenuManager == null) return;

            bool jumpHeld = JumpHeld(p);
            Collider col = null; float surface = 0f;
            bool water = Lessons.Swim.CanUse && FindWater(p, out col, out surface);
            bool sand = !water && Lessons.Sand.CanUse && FindSand(p, out col, out surface);
            // a climb out keeps going once the feet leave the water or sand, up to the climb height over where it started
            bool goingOn = !water && !sand && climbFrame == Time.frameCount - 1 && jumpHeld;
            if (goingOn) surface = climbSurface;
            else if (!water && !sand) return;
            InWater = water; InSand = sand;
            Vector3 feet = p.transform.position;
            float depth = surface - feet.y;
            Surface = surface; Depth = depth;

            Vector3 moveDir = MoveDirection(p);
            bool intoBank = jumpHeld && moveDir.sqrMagnitude > 0.01f && Blocked(p, moveDir);
            bool sliding = jumpHeld && p.isPlayerSliding && p.thisController.isGrounded;
            Climbing = (intoBank || sliding) && (goingOn ? p.transform.position.y < surface + Plugin.ClimbHeight.Value : !water || depth > ClimbMinDepth);
            if (Climbing) { climbFrame = Time.frameCount; climbSurface = surface; }
            if (goingOn && !Climbing) return;
            FloatingInSand = sand && jumpHeld;
            Swimming = water && depth > DeepEnough || Climbing;
            if (!Swimming) return;

            // up and down: the game's Move uses fallValue as the vertical speed this frame
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            float eyes = p.gameplayCamera.transform.position.y - feet.y;
            float top = Climbing ? surface + Plugin.ClimbHeight.Value : surface - eyes + EyesAbove;
            float v;
            if (jumpHeld) v = feet.y < top ? Mathf.Min(Plugin.RiseSpeed.Value, (top - feet.y) / dt) : 0f;
            else v = -Plugin.SinkSpeed.Value;
            // a fall into water slows quickly. Only a real fall: once swimming, start from our own speed, because the game
            // sets fallValue to -7 on the ground and again the moment you leave it without a jump (isFallingNoJump)
            float from = lastFrame == Time.frameCount - 1 ? lastV : p.fallValue;
            if (!p.thisController.isGrounded && from < v - 1f) v = Mathf.MoveTowards(from, v, FallBraking * dt);
            lastV = v; lastFrame = Time.frameCount;
            p.fallValue = v;
            p.fallValueUncapped = Mathf.Max(v, FallSpeedFloor);
            p.takingFallDamage = false;

            if (water)
            {
                // across: SwimSpeedPercent of walking speed instead of the game's ~31%
                // never slower than the player already moves here (Lategame Upgrades' Rubber Boots lower or clear the slow-down)
                float pct = Mathf.Clamp(Plugin.SwimSpeed.Value, GameWaterPercent, 100) / 100f;
                bool slowed = p.isMovementHindered > 0 || p.movementHinderedPrev > 0;
                float now = slowed ? 1f / (2f * Mathf.Max(p.hinderedMultiplier, 0.01f)) : 1f;
                if (now < pct)
                {
                    savedMultiplier = p.hinderedMultiplier;
                    p.hinderedMultiplier = 1f / (2f * pct);
                    p.movementHinderedPrev = 1;
                    changedMultiplier = true;
                }
            }
#if DEBUG
            if (TestPush != Vector3.zero) p.externalForces += TestPush;
#endif
        }

        /// <summary>After the game's Update, even when it threw: the speed multiplier changed for this frame goes back.</summary>
        static Exception Finalizer(PlayerControllerB __instance, Exception __exception)
        {
            if (changedMultiplier) { __instance.hinderedMultiplier = savedMultiplier; changedMultiplier = false; }
#if DEBUG
            // the move keys' stand-in for a frame where swimming didn't run
            if (!Swimming && TestPush != Vector3.zero && __instance == GameNetworkManager.Instance?.localPlayerController)
                __instance.thisController.Move(TestPush * Time.deltaTime);
#endif
            return __exception;
        }

        /// <summary>The game's water the player is in (the game itself keeps the last one touched in
        /// underwaterCollider), and the height of its surface above the player.</summary>
        internal static bool FindWater(PlayerControllerB p, out Collider col, out float surface)
        {
            surface = 0f;
            col = p.underwaterCollider;
            if (col == null || !col.enabled || !col.gameObject.activeInHierarchy) return false;
            // the game's own water, or another mod's (Liminal Pools' pool water and itolib's water zones set the same field)
            var q = col.GetComponent<QuicksandTrigger>();
            if (q != null && (!q.isWater || q.isInsideWater != p.isInsideFactory)) return false;
            Vector3 feet = p.transform.position;
            if (!Inside(col, feet + Vector3.up * FeetProbe) && !Inside(col, feet + Vector3.up * ChestProbe)) return false;
            surface = Top(col, feet);
            return true;
        }

        /// <summary>Quicksand around the player's feet: a QuicksandTrigger that isn't water (any layer, triggers only).</summary>
        internal static bool FindSand(PlayerControllerB p, out Collider col, out float surface)
        {
            col = null; surface = 0f;
            Vector3 feet = p.transform.position;
            int n = Physics.OverlapCapsuleNonAlloc(feet - Vector3.up * FeetProbe, feet + Vector3.up * ChestProbe, SandProbeRadius, hits, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                var c = hits[i];
                if (c == null || !c.isTrigger) continue;
                var q = c.GetComponent<QuicksandTrigger>();
                if (q == null || q.isWater) continue;
                col = c;
                surface = Top(c, feet);
                return true;
            }
            return false;
        }

        /// <summary>The height of the collider's surface straight above (or below) a point; its highest point when a ray
        /// from above misses it.</summary>
        static float Top(Collider col, Vector3 at)
        {
            float top = col.bounds.max.y;
            var down = new Ray(new Vector3(at.x, top + 1f, at.z), Vector3.down);
            return col.Raycast(down, out var hit, top + 1f - at.y + 2f) ? hit.point.y : top;
        }

        static bool Inside(Collider col, Vector3 point)
        {
            // ClosestPoint only works on these shapes; for the rest the bounding box has to do
            bool closestWorks = col is BoxCollider || col is SphereCollider || col is CapsuleCollider || (col is MeshCollider m && m.convex);
            if (!closestWorks) return col.bounds.Contains(point);
            return (col.ClosestPoint(point) - point).sqrMagnitude < 0.0004f;
        }

        internal static bool JumpHeld(PlayerControllerB p)
        {
#if DEBUG
            if (TestJumpHeld) return true;
#endif
            if (p.quickMenuManager.isMenuOpen) return false;
            try
            {
                if (jump == null) jump = InputSystem.actions?.FindAction("Jump");
                return jump != null && jump.IsPressed();
            }
            catch { return false; }   // asked every frame: no input system (yet) is the same as Jump not held
        }

        static Vector3 MoveDirection(PlayerControllerB p)
        {
#if DEBUG
            if (TestPush != Vector3.zero) return new Vector3(TestPush.x, 0f, TestPush.z).normalized;
#endif
            Vector2 m = p.moveInputVector;
            if (m.sqrMagnitude < 0.04f) return Vector3.zero;
            Vector3 d = p.transform.forward * m.y + p.transform.right * m.x;
            d.y = 0f;
            return d.normalized;
        }

        /// <summary>Something solid just ahead at knee or chest height: a bank, a ledge, a wall.</summary>
        static bool Blocked(PlayerControllerB p, Vector3 dir)
        {
            float reach = p.thisController.radius + BankReach;
            int mask = StartOfRound.Instance.collidersAndRoomMaskAndDefault;
            Vector3 feet = p.transform.position;
            return Physics.Raycast(feet + Vector3.up * KneeHeight, dir, reach, mask, QueryTriggerInteraction.Ignore)
                || Physics.Raycast(feet + Vector3.up * ChestHeight, dir, reach, mask, QueryTriggerInteraction.Ignore);
        }
    }

    /// <summary>Sand Lessons: while the local player holds Jump in quicksand, the game's "can I sink here?" check says no.
    /// The game then does the rest itself: it stops the sinking (and tells the other players, StopSinkingServerRpc),
    /// floats the player back up (sinkingValue down at its own 0.75 a second) and lifts the quicksand's slow-down.
    /// Let go and the sinking starts again. Water isn't touched (it uses the same check).</summary>
    [HarmonyPatch(typeof(PlayerControllerB), "CheckConditionsForSinkingInQuicksand")]
    internal static class SandFloat
    {
        static void Postfix(PlayerControllerB __instance, ref bool __result)
        {
            // only quicksand asks this, so no need to look for the sand ourselves: it's sand unless the player is in water
            // (the water box itself: the game's isUnderwater can stay set after leaving the water). Quicksand wins: March's
            // water boxes reach under the ground, so a pit lower than the water line is inside one
            if (__result && __instance == GameNetworkManager.Instance?.localPlayerController && Plugin.On && Lessons.Sand.CanUse
                && Swimmer.JumpHeld(__instance) && (Swimmer.FindSand(__instance, out _, out _) || !Swimmer.FindWater(__instance, out _, out _)))
                __result = false;
        }
    }
}
