using System;
using System.Collections.Generic;
using UnityEngine;

namespace Crownfall.Presentation
{
    /// <summary>Small pooled visual projectiles. Combat simulation owns damage and hit authority.</summary>
    public sealed class MedievalProjectileEmitter : MonoBehaviour
    {
        public GameObject projectileVisual;
        public Transform muzzle;
        public Vector3 visualForward = Vector3.up;
        public float visualScale = 1f;
        public float speed = 13f;
        public float arcHeight = .33f;
        public int InFlightCount => flights.Count;
        public Transform PreviewTarget { get; set; }

        struct Flight
        {
            public GameObject visual;
            public Vector3 start, destination;
            public float duration, elapsed, arc;
            public Action<Vector3> arrived;
        }

        readonly List<Flight> flights = new List<Flight>(2);
        readonly Stack<GameObject> pool = new Stack<GameObject>(2);

        // Called once by the retargeted hunting clip at release, never during draw.
        public void ReleaseHuntingArrow()
        {
            if (PreviewTarget) Launch(PreviewTarget.position);
        }

        public bool Launch(Vector3 destination, Action<Vector3> arrived = null)
        {
            if (!projectileVisual || !muzzle || !isActiveAndEnabled) return false;
            var start = muzzle.position;
            float distance = Vector3.Distance(start, destination);
            if (!(distance > .02f) || float.IsInfinity(distance)) return false;
            var visual = pool.Count > 0 ? pool.Pop() : CreateVisual();
            visual.name = "Arrow in flight";
            var flight = new Flight {
                visual = visual, start = start, destination = destination,
                duration = distance / Mathf.Max(1, speed), arc = Mathf.Min(arcHeight, distance * .13f), arrived = arrived
            };
            Position(flight, 0);
            visual.SetActive(true);
            flights.Add(flight);
            return true;
        }

        GameObject CreateVisual()
        {
            var visual=Instantiate(projectileVisual);
            visual.transform.localScale*=visualScale;
            return visual;
        }

        void Update() => Advance(Time.deltaTime);

        public void Advance(float dt)
        {
            for (int i = flights.Count - 1; i >= 0; i--)
            {
                var flight = flights[i];
                flight.elapsed += Mathf.Max(0, dt);
                float t = Mathf.Clamp01(flight.elapsed / flight.duration);
                Position(flight, t);
                if (t < 1) { flights[i] = flight; continue; }
                flights.RemoveAt(i);
                flight.visual.SetActive(false);
                pool.Push(flight.visual);
                flight.arrived?.Invoke(flight.destination);
            }
        }

        void Position(Flight flight, float t)
        {
            Vector3 arc = Vector3.up * (4 * flight.arc);
            Vector3 position = Vector3.LerpUnclamped(flight.start, flight.destination, t) + arc * (t * (1 - t));
            Vector3 tangent = flight.destination - flight.start + arc * (1 - 2 * t);
            flight.visual.transform.SetPositionAndRotation(position,
                Quaternion.FromToRotation(visualForward, tangent.normalized));
        }

        void OnDisable()
        {
            foreach (var flight in flights)
            {
                flight.visual.SetActive(false);
                pool.Push(flight.visual);
            }
            flights.Clear();
        }

        void OnDestroy()
        {
            foreach (var visual in pool)
            {
                if (!visual) continue;
                if (Application.isPlaying) Destroy(visual);
                else DestroyImmediate(visual);
            }
        }
    }
}
