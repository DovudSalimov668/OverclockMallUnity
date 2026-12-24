using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    // The floors above the shops. Each one is a small world: this file has the tools, the others the ideas.
    public static partial class StoreSceneBuilder
    {
        static System.Random dice;
        static float ground; // the height of the floor that is being built
        static readonly List<Vector3> pads = new();
        static readonly List<(int floor, Drifter.Thing thing)> drifting = new();

        static void BuildWorlds()
        {
            pads.Clear();
            drifting.Clear();
            World(1, Volcano);
            World(4, Jungle);
            World(5, Ocean);
            World(6, Candy);
            World(7, Ice);
            World(8, Space);
            World(9, Sky);
        }

        static void World(int floor, System.Action<FloorTheme> build)
        {
            dice = new System.Random(floor * 77 + 5);
            ground = floor * plan.floorHeight;
            build(FloorTheme.Of(themes, floor));
        }

        static float Roll(float from, float to) => from + (to - from) * (float)dice.NextDouble();
        static Vector3 At(float x, float y, float z) => new(x, ground + y, z);

        // You bump into it, but you don't see it. The shape you see is drawn on its own.
        static void Solid(Vector3 min, Vector3 max) => plan.Boxes.Add(new() { kind = "world", material = "paint", color = "#ffffff", use = "hidden", min = min, max = max });

        static void SolidPost(Vector3 foot, float radius, float height) =>
            Solid(foot - new Vector3(radius, 0, radius) * 0.85f, foot + new Vector3(radius * 0.85f, height, radius * 0.85f));

        static void Block(Material material, Vector3 min, Vector3 max)
        {
            mesher.Add(material, min, max);
            Solid(min, max);
        }

        // A place for a part. The zone says which kinds of parts lie there.
        static void Treasure(string zone, float x, float y, float z) => plan.rawLoot.Add(new JArray(zone, x, ground + y, z));

        // A low stand with a glowing edge and three parts on it.
        static void LootStand(FloorTheme theme, float x, float z, Material body)
        {
            string[] zones = { "pc", "drones", "solar", "audio", "repair", "arcade", "mobile", "appliances" };
            mesher.Turned(body, At(x, 0, z), Quaternion.identity, 20, (0.95f, 0), (0.95f, 0.12f), (0.62f, 0.3f), (0.62f, 0.72f), (0.9f, 0.86f), (0.9f, 0.95f), (0, 0.95f));
            mesher.Ring(materials.Shine(theme.neon), At(x, 0.87f, z), Quaternion.identity, 0.9f, 0.035f);
            SolidPost(At(x, 0, z), 0.95f, 0.95f);
            for (int i = 0; i < 3; i++)
            {
                float angle = i * 2.1f + x;
                Treasure(zones[dice.Next(zones.Length)], x + Mathf.Cos(angle) * 0.5f, 0.97f, z + Mathf.Sin(angle) * 0.5f);
            }
        }

        // Rows of stands along the hall, so that every floor is worth a visit.
        static void LootStands(FloorTheme theme, Material body)
        {
            foreach (float z in new[] { -15.5f, 15.5f })
                for (float x = -58; x <= 60; x += 14.5f) LootStand(theme, x + (z > 0 ? 4 : 0), z, body);
        }

        // Things that move are objects of their own.
        static void Drift(int floor, Transform body, Vector3 middle, Vector3 way, float speed, bool looksAhead)
        {
            body.SetParent(store);
            body.position = middle;
            foreach (var part in body.GetComponentsInChildren<Transform>()) part.gameObject.isStatic = false;
            drifting.Add((floor, new() { body = body, middle = middle, way = way, speed = speed, start = Roll(0, 1), looksAhead = looksAhead }));
        }

        // Draws into a mesh of its own instead of into the building.
        static Transform OwnMesh(string name, System.Action<BoxMesher> draw)
        {
            var one = new BoxMesher(name);
            draw(one);
            var piece = new GameObject(name).transform;
            one.Build(piece, mesh => UnityEditor.AssetDatabase.AddObjectToAsset(mesh, MallMeshPath));
            return piece;
        }

        static void SetUpWorlds(PlayerMovement player, Hud hud)
        {
            var mood = Object.FindAnyObjectByType<FloorMood>();
            foreach (var group in drifting.GroupBy(d => d.floor))
            {
                var drifter = new GameObject($"Drifting Things Floor {group.Key}").AddComponent<Drifter>();
                drifter.transform.SetParent(store);
                Set(drifter, "mood", mood);
                drifter.Things = group.Select(g => g.thing).ToArray();
                var edit = new UnityEditor.SerializedObject(drifter);
                edit.FindProperty("floor").intValue = group.Key;
                edit.ApplyModifiedPropertiesWithoutUndo();
            }
            BuildRules(mood, player, hud);
        }
    }
}
