using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;

namespace CustomIslandAPI
{
    public static class IslandManager
    {
        public static Dictionary<int, string> sceneIndexes = new Dictionary<int, string>();
        public static Dictionary<string, string> regions = new Dictionary<string, string>
        {
            {"alankh", "A"},
            {"emerald", "E"},
            {"medi", "M"},
            {"lagoon", "L"},
            {"chronos", "chronos"}
        };

        public static void NewRegion(String name, Currency currency, int[] ports)
        {
            // create the name and ID
            if (regions.ContainsKey(name))
                return;

            string id = "";

            for (int i = 1; i < name.Length; i++)
            {
                if (!regions.ContainsKey(name.Substring(0, i)))
                {
                    id = name.Substring(0, i);
                    break;
                }
            }

            regions.Add(name, id);

            


            // create an equal amount of trader boats as there are IDs in `ports`
            // populate them
            // do not add custom islands yet
        }

        public static void InitialiseIsland(GameObject island, int index, string region, Currency currency, bool capital, bool isolated)
        {
            IslandMarket market = island.GetComponentInChildren<IslandMarket>(true);

            if (capital)
            {
                AddLongTraderBoat(market);
            }

            if (!isolated)
            {
                AddLocalTraderBoat(region, market);
            } 
            else
            {
                AddIsolatedTraderBoat(island.name, market);
            }

            AddDestinationPorts(island.GetComponentInChildren<Port>());
            InitialiseShaders(island.transform);
            AddCargoCarrier(index, currency);
        }

        /// <summary>
        /// Add an island to the local, regional, trader boat network
        /// </summary>
        /// <param name="region">The region which the island belongs to</param>
        /// <param name="market">The island's market</param>
        public static void AddLocalTraderBoat(string region, IslandMarket market)
        {
            // if region has not properly been setup, fuck off
            if (!regions.ContainsKey(region))
            {
                Debug.LogError($"[CustomIslandAPI] While adding local traders could not find {region} in regions list!");
                return;
            }

            // find all the trader boats of the region
            TraderBoat[] objects = GameObject.FindObjectsOfType<TraderBoat>();
            Regex pattern = new Regex($@"^TraderBoat\({Regex.Escape(regions[region])}\)( \(\d+\))?$");
            List<TraderBoat> boats = new List<TraderBoat>();

            foreach (TraderBoat boat in objects)
            {
                if (pattern.IsMatch(boat.name))
                {
                    boats.Add(boat);
                }
            }

            // lets have a look
            Debug.LogWarning($"Length of boats of {region} found: {boats.Count}");

            // add another local boat for each island
            GameObject b = new GameObject()
            {
                name = $"TraderBoat({regions[region]}) ({boats.Count + 1})"
            };

            TraderBoat tb = b.AddComponent<TraderBoat>();
            tb.goodsCapacity = 6;
            tb.weightCapacity = 800;
            tb.destinations = boats.Last().destinations;
            tb.islandWaitTime = 0.05f;
            tb.debugTravelTime = 0.05f;

            boats.Add(tb);

            // loop through each boat and add destinations
            foreach (TraderBoat boat in boats)
            {
                Array.Resize(ref boat.destinations, boat.destinations.Length + 1);
                boat.destinations[boat.destinations.Length - 1] = market;
            }
        }

        /// <summary>
        /// Add a capital island to the network of long trader boats travelling between archipelagos
        /// </summary>
        /// <param name="market">The island's market</param>
        public static void AddLongTraderBoat(IslandMarket market)
        {
            // add this new destination to all existing ones
            GameObject[] objects = GameObject.FindObjectsOfType<GameObject>();
            Regex pattern = new Regex(@"^TraderBoat\(long\) \(\d+\)$");
            IslandMarket[] markets = [];
            int boats = 0;

            foreach (GameObject boat in objects)
            {
                if (pattern.IsMatch(boat.name))
                {
                    boats++;

                    TraderBoat d = boat.GetComponent<TraderBoat>();

                    // resize array
                    Array.Resize(ref d.destinations, d.destinations.Length + 1);

                    // add new market
                    d.destinations[d.destinations.Length - 1] = market;
                    markets = d.destinations;
                }
            }

            // add one extra long trader boat
            GameObject tb = new GameObject
            {
                name = $"TraderBoat(long) ({boats + 1})"
            };

            TraderBoat data = tb.AddComponent<TraderBoat>();
            data.goodsCapacity = 20;
            data.weightCapacity = 99999999;
            data.destinations = markets;
            data.islandWaitTime = 0.2f;
            data.debugTravelTime = 0.03f;
        }

        /// <summary>
        /// Create a new network of trader boats for a remote island -- like Chronos
        /// </summary>
        /// <param name="market">The island's market</param>
        public static void AddIsolatedTraderBoat(string island, IslandMarket market)
        {
            IslandMarket[] markets =
            [
                GameObject.Find("island 1 A (gold rock)/port A0 (Gold Rock)").gameObject.GetComponent<IslandMarket>(),
                GameObject.Find("island 9 E (dragon cliffs)/port E 9 (Dragon cliffs)").gameObject.GetComponent<IslandMarket>(),
                GameObject.Find("island 15 M (Fort)/port M 15 Fort").gameObject.GetComponent<IslandMarket>(),
                market
            ];         

            // create three new long-distance trader boats
            for (int i = 0; i < 3; i++)
            {
                GameObject tb = new GameObject
                {
                    name = $"TraderBoat({island}) ({i + 1})"
                };

                TraderBoat data = tb.AddComponent<TraderBoat>();
                data.goodsCapacity = 24;
                data.weightCapacity = 99999999;
                data.destinations = markets;
                data.islandWaitTime = 0.2f;
                data.debugTravelTime = 0.03f;
            }
        }

        public static void InitialiseShaders(Transform parent)
        {
            Renderer[] renderers = parent.GetComponentsInChildren<Renderer>(true);

            foreach (Renderer renderer in renderers)
            {
                foreach (Material material in renderer.sharedMaterials)
                {
                    if (material != null && material.shader != null)
                    {
                        Shader shader = Shader.Find(material.shader.name);
                        material.shader = shader;
                    }
                }
            }
        }

        public static void AddCargoCarrier(int index, Currency currency)
        {
            GameObject obj = GameObject.Find("_shifting world/OVRPlayerController (observer)/head (cam)/OVRCameraRig/TrackingSpace/LeftHandAnchor/LeftControllerAnchor/touch grabber (left)/Go Pointer/cargo carriers");
            CargoCarrier component = obj.AddComponent<CargoCarrier>();
            component.portIndex = index;
            component.currency = currency;
            component.transportPriceMult = 2f;
            component.storagePriceMult = 1f;

            MethodInfo awake = AccessTools.Method(typeof(CargoCarrier), "Awake");
            awake.Invoke(component, null);
        }

        public static void AddDestinationPorts(Port port)
        {
            Port grc = GameObject.Find("island 1 A (gold rock)/port A0 (Gold Rock)").GetComponent<Port>();
            Port dc = GameObject.Find("island 9 E (dragon cliffs)/port E 9 (Dragon cliffs)").GetComponent<Port>();
            Port fort = GameObject.Find("island 15 M (Fort)/port M 15 Fort").GetComponent<Port>();

            Port[] ports = [
                grc,
                dc,
                fort
            ];

            FieldInfo field = AccessTools.Field(typeof(Port), "destinationPorts");
            field.SetValue(port, ports);

            AddPortToExisting(grc, port);
            AddPortToExisting(dc, port);
            AddPortToExisting(fort, port);
        }

        private static void AddPortToExisting(Port existing, Port addition)
        {
            // get existing destinations
            // expand array size
            // +addition
            // set destinations
            FieldInfo field = AccessTools.Field(typeof(Port), "destinationPorts");
            Port[] ports = (Port[])field.GetValue(existing);

            Array.Resize(ref ports, ports.Length + 1);
            ports[ports.Length - 1] = addition;

            field.SetValue(existing, ports);
        }
    }
}
