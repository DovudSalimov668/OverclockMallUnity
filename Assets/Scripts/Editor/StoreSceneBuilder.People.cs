using System.Linq;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    // The people who work against you: what each kind looks like.
    public static partial class StoreSceneBuilder
    {
        static readonly (string kind, string file)[] people =
        {
            ("guard", "Security_Male_01"), ("guardess", "Security_Female_01"), ("officer", "Police_Male_01"), ("riot", "Police_Female_01"),
            ("soldier", "Military_Male_01"), ("commando", "Military_Male_03"), ("sniper", "Military_Female_01"), ("fireman", "Fire_Male_01"),
            ("builder", "Construction_Male_01"), ("medic", "Medical_Male_01"), ("director", "Business_Male_01"), ("runner", "Sports_Male_02")
        };

        static AnimatedModel[] PeopleLooks() => people.Select(p =>
        {
            var model = TerminatorMaker.BuildPerson(p.file, piece => materials.ForPerson(PeopleImporter.Folder + p.file, piece));
            // In these files the body lies on its back, so its height may be the depth of the box.
            Vector3 box = model != null ? model.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh.bounds.size : Vector3.one;
            float height = Mathf.Max(box.y, box.z);
            return new AnimatedModel { kind = p.kind, model = model, modelHeight = height, runSpeed = 2.6f, walkPace = 1.15f, runPace = 4.6f };
        }).ToArray();

        // Guards on the shop floors, workers and soldiers below, and special people in the worlds above.
        static void PeoplePosts(RobotSpawner spawner)
        {
            void Put(string kind, int count, int floor, float x, float z) => Post(spawner, kind, count, new(x, floor * plan.floorHeight, z), x > 0 ? -90 : 90);
            Put("guard", 1, 0, -40, -11); Put("guardess", 1, 0, 48, 11); Put("runner", 2, 0, 20, 12);
            Put("officer", 2, 1, -34, 11); Put("medic", 1, 1, -32, 12); Put("guardess", 1, 1, 34, -11);
            Put("riot", 1, 2, 10, -11); Put("officer", 1, 2, 12, -12); Put("runner", 3, 2, -20, 11);
            Put("director", 1, 3, -10, 11); Put("guard", 2, 3, -13, 11); Put("fireman", 1, 3, 40, -11);
            Put("builder", 2, -1, 8, 14); Put("soldier", 2, -1, -46, -10); Put("commando", 1, -1, 48, -8);
            string[] above = { "soldier", "riot", "fireman", "commando", "officer", "builder" };
            for (int floor = plan.ShopFloors; floor < plan.floors; floor++)
            {
                float side = floor % 2 == 0 ? 1 : -1;
                Put(above[(floor - plan.ShopFloors) % above.Length], 2, floor, 16 * side, -11);
                Put(floor % 2 == 0 ? "sniper" : "medic", 1, floor, 52 * side, 12);
            }
        }
    }
}
