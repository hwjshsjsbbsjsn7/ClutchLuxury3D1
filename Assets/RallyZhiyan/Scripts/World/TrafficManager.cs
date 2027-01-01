using System.Collections.Generic;
using UnityEngine;
using RallyZhiyan.Vehicles;

namespace RallyZhiyan.World
{
    public class TrafficCarAgent : MonoBehaviour
    {
        public float speedMs = 18f;
        public bool oncoming = false;
        public int laneIndex = 2;

        private void Update()
        {
            float dir = oncoming ? -1f : 1f;
            transform.Translate(Vector3.forward * (speedMs * dir * Time.deltaTime), Space.World);
        }

        private void OnTriggerEnter(Collider other)
        {
            var player = other.GetComponentInParent<CarController>();
            if (player != null)
            {
                player.OnTrafficCollision();
            }
        }
    }

    public class TrafficManager : MonoBehaviour
    {
        public Transform playerTransform;
        public GameObject[] trafficCarPrefabs;
        public int maxTrafficCars = 12;
        public float spawnAheadZ = 160f;
        public float despawnBehindZ = 45f;

        private static readonly float[] LaneCentersX = { -6.0f, -2.0f, 2.0f, 6.0f };
        private readonly List<TrafficCarAgent> _active = new List<TrafficCarAgent>();

        private void Update()
        {
            if (playerTransform == null || trafficCarPrefabs == null || trafficCarPrefabs.Length == 0) return;

            for (int i = _active.Count - 1; i >= 0; i--)
            {
                if (_active[i] == null || _active[i].transform.position.z < playerTransform.position.z - despawnBehindZ)
                {
                    if (_active[i] != null) Destroy(_active[i].gameObject);
                    _active.RemoveAt(i);
                }
            }

            while (_active.Count < maxTrafficCars)
            {
                SpawnTrafficCar();
            }
        }

        private void SpawnTrafficCar()
        {
            int lane = Random.Range(0, 4);
            bool oncoming = lane < 2;
            float z = playerTransform.position.z + Random.Range(60f, spawnAheadZ);
            Vector3 pos = new Vector3(LaneCentersX[lane], 0f, z);
            Quaternion rot = oncoming ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;

            var prefab = trafficCarPrefabs[Random.Range(0, trafficCarPrefabs.Length)];
            GameObject go = Instantiate(prefab, pos, rot, transform);
            var agent = go.GetComponent<TrafficCarAgent>() ?? go.AddComponent<TrafficCarAgent>();
            agent.laneIndex = lane;
            agent.oncoming = oncoming;
            agent.speedMs = Random.Range(14f, 24f);
            _active.Add(agent);
        }
    }
}
