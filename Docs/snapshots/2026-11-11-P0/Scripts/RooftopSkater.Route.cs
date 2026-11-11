using UnityEngine;

namespace StreetSkate
{
    public sealed partial class RooftopSkater
    {
        private RooftopRouteChallenge routeChallenge;
        private Vector2 routePosition;
        private Collider2D routeRail;
        private Collider2D lastJumpRail;
        private bool routeHasSupport;
        private bool routeAirborne;

        internal event System.Action<Vector2> RouteSampled;

        internal void ObserveRoute(RooftopRouteChallenge challenge)
        {
            routeChallenge = challenge;
        }

        private void ResetRouteMotion()
        {
            routePosition = body.position;
            routeRail = null;
            lastJumpRail = null;
            routeHasSupport = false;
            routeAirborne = false;
        }

        private void ObserveRouteMotion(bool grounded, Collider2D rail, Collider2D wallSurface, int contactCount)
        {
            if (routeChallenge == null) return;

            Vector2 position = body.position;
            Collider2D deck = rail == null ? FindRouteDeckContact(wallSurface, contactCount) : null;
            bool leavingSupport = !grounded && deck == null && routeHasSupport;
            Collider2D continuousRail = routeRail == GrindingRail ? routeRail : null;
            routeChallenge.ObserveMotion(routePosition, position, routeAirborne, continuousRail);
            routePosition = position;

            if (deck != null && routeAirborne)
            {
                routeChallenge.ObserveAction(RooftopRouteChallenge.Action.Land, position, deck);
            }
            if (leavingSupport && !routeAirborne)
            {
                routeChallenge.ObserveAction(RooftopRouteChallenge.Action.Air, position);
            }
            if (GrindingRail != null && continuousRail == null)
            {
                routeChallenge.ObserveAction(RooftopRouteChallenge.Action.Grind, position, GrindingRail);
            }

            if (rail != null || deck != null)
            {
                routeHasSupport = true;
                routeAirborne = false;
            }
            else if (leavingSupport)
            {
                routeAirborne = true;
            }

            if (grounded) lastJumpRail = rail;
            routeRail = GrindingRail;
        }

        private Collider2D FindRouteDeckContact(Collider2D wallSurface, int contactCount)
        {
            Collider2D deck = null;
            float bestUp = 0f;
            for (int i = 0; i < contactCount; i++)
            {
                ContactPoint2D contact = contacts[i];
                Collider2D surface = contact.collider;
                if (surface == null || !surface.enabled) continue;

                float minimumUp = surface == wallSurface ? 0.3f : 0.55f;
                if (contact.normal.y < minimumUp || contact.normal.y <= bestUp || System.Array.IndexOf(rails, surface) >= 0) continue;

                Vector2 relativeVelocity = body.velocity;
                if (surface.attachedRigidbody != null) relativeVelocity -= surface.attachedRigidbody.velocity;
                if (Vector2.Dot(relativeVelocity, contact.normal) > 0.75f) continue;

                bestUp = contact.normal.y;
                deck = surface;
            }

            return deck;
        }

        private void ObserveRouteOllie()
        {
            if (routeChallenge == null) return;

            routeChallenge.ObserveAction(RooftopRouteChallenge.Action.Ollie, body.position, lastJumpRail);
            routeHasSupport = true;
            routeAirborne = true;
            routeRail = null;
            lastJumpRail = null;
        }

        private void ObserveRouteLoop(RooftopLoopTrack loop)
        {
            if (routeChallenge == null) return;

            routePosition = body.position;
            routeHasSupport = true;
            routeChallenge.ObserveAction(RooftopRouteChallenge.Action.Loop, routePosition, loop);
        }

        private void ObserveGuidedRoute()
        {
            if (routeChallenge == null) return;

            routePosition = body.position;
            routeAirborne = false;
            routeRail = null;
            lastJumpRail = null;
            RouteSampled?.Invoke(routePosition);
        }
    }
}
