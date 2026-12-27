using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    // Realistic cars that you can drive, from mint.gg and Khronos. The wheels are parts of their own.
    public static partial class StoreSceneBuilder
    {
        /// <summary>What we know about a model: where its wheels are, and where the driver's eyes are.</summary>
        static readonly Dictionary<string, (float back, float front, float radius, Vector3 eyes)> carShapes = new()
        {
            ["Police"] = (-1.37f, 1.51f, 0.36f, new(-0.38f, 1.22f, 0.15f)), ["Taxi"] = (-1.36f, 1.4f, 0.36f, new(-0.36f, 1.25f, 0.2f)),
            ["Suv"] = (-1.39f, 1.54f, 0.47f, new(-0.42f, 1.7f, 0.25f)), ["Sports"] = (-1.42f, 1.23f, 0.36f, new(-0.36f, 1, -0.05f)),
            ["Racing"] = (-1.5f, 1.35f, 0.37f, new(-0.36f, 1.02f, -0.1f)), ["Hatchback"] = (-1.34f, 1.17f, 0.32f, new(-0.36f, 1.22f, 0)),
            ["Electric"] = (-1.52f, 1.32f, 0.36f, new(-0.36f, 0.93f, 0)), ["Ambulance"] = (-1.366f, 1.67f, 0.42f, new(-0.45f, 1.72f, 0.85f)),
            ["FireTruck"] = (-2, 2.12f, 0.57f, new(-0.6f, 2.2f, 2.65f)), ["Van"] = (-1.78f, 1.93f, 0.38f, new(-0.45f, 1.75f, 1.05f)),
            ["Pickup"] = (-1.63f, 1.93f, 0.485f, new(-0.42f, 1.8f, 0.45f)), ["Concept"] = (-1.31f, 1.485f, 0.385f, new(0, 0.93f, 0.25f)) // here you sit in the middle
        };

        /// <summary>One parked car. "topSpeed" is in meters per second.</summary>
        static void PlaceCar(Transform parent, string file, string title, Vector3 place, float turn, float topSpeed, float acceleration)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{RealCarImporter.Folder}{file}/{file}.obj");
            if (model == null) return; // the downloaded files are missing
            var shape = carShapes[file];
            var car = new GameObject(title); // it is measured in the middle of the world, and moved at the end
            var look = Object.Instantiate(model, car.transform);
            look.name = "Model";
            bool isConcept = file == "Concept";
            var parts = look.GetComponentsInChildren<MeshRenderer>();
            foreach (var part in parts)
                part.sharedMaterial = isConcept ? materials.ForConcept(Regex.Match(part.name, "__(m[0-9]+)").Groups[1].Value) : materials.ForRealCar(file);

            Bounds box = default;
            foreach (var part in parts.Where(p => !p.name.StartsWith("wheel")))
                if (box.size == Vector3.zero) box = part.bounds;
                else box.Encapsulate(part.bounds);

            // Every wheel turns around its own middle.
            var wheels = new[] { "front-left", "front-right", "back-left", "back-right" }.Select(name =>
            {
                var own = parts.Where(p => p.name.StartsWith("wheel-" + name)).ToArray();
                Bounds round = own[0].bounds;
                foreach (var part in own) round.Encapsulate(part.bounds);
                var axle = new GameObject("Wheel " + name).transform;
                axle.SetParent(car.transform, false);
                axle.position = new(round.center.x, shape.radius, name.StartsWith("front") ? shape.front : shape.back);
                foreach (var part in own) part.transform.SetParent(axle, true);
                return axle;
            }).ToArray();

            // The box starts above the floor, so that small steps don't stop the car. The mirrors may touch things.
            var body = car.AddComponent<Rigidbody>();
            (body.mass, body.angularDamping, body.interpolation) = (file == "FireTruck" ? 9000 : 1400, 1.5f, RigidbodyInterpolation.Interpolate);
            (body.isKinematic, body.collisionDetectionMode) = (true, CollisionDetectionMode.ContinuousSpeculative);
            var solid = car.AddComponent<BoxCollider>();
            float low = Mathf.Max(0.35f, shape.radius);
            solid.center = new(0, (box.max.y + low) / 2, box.center.z);
            solid.size = new(box.size.x * 0.86f, box.max.y - low, box.size.z * 0.97f);
            solid.sharedMaterial = SlipperyCar();

            car.AddComponent<Car>().Setup(topSpeed, acceleration, wheels, shape.radius, shape.eyes, isConcept ? null : CarInside(car.transform, shape.eyes, box.size.x));
            car.transform.SetParent(parent, false);
            car.transform.SetLocalPositionAndRotation(place, Quaternion.Euler(0, turn, 0));
        }

        // The dashboard and the front seats. You only see them when you look through the driver's eyes.
        static GameObject CarInside(Transform car, Vector3 eyes, float width)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(RealCarImporter.Folder + "Dashboard/Dashboard.obj");
            if (model == null) return null;
            var inside = Object.Instantiate(model, car);
            inside.name = "Inside";
            inside.transform.localRotation = Quaternion.Euler(0, 180, 0);
            float size = width * 0.8f / 1.83f;
            inside.transform.localScale = Vector3.one * size;
            inside.transform.localPosition = eyes - new Vector3(-0.42f, 0.62f, -0.35f) * size;
            foreach (var part in inside.GetComponentsInChildren<MeshRenderer>()) part.sharedMaterial = materials.ForRealCar("Dashboard");
            inside.SetActive(false);
            return inside;
        }

        // Three in the parking garage, on the lanes between the parked ones.
        static void MallCars()
        {
            var cars = new GameObject("Cars to drive").transform;
            PlaceCar(cars, "Taxi", "Taxi", new(-40, Low, 4), 90, 16, 8);
            PlaceCar(cars, "Sports", "Sports Car", new(-22, Low, 26), 90, 21, 12);
            PlaceCar(cars, "Racing", "Racing Car", new(-30, Low, -10), 90, 24, 14);
        }

        // Ten on the campus: along the road in front, and behind the buildings.
        static void CampusCars()
        {
            var cars = CampusHolder("Cars to drive");
            PlaceCar(cars, "Police", "Police Car", new(-26, 0, -45), 90, 22, 11);
            PlaceCar(cars, "Taxi", "Taxi", new(-38, 0, -45), 90, 18, 8);
            PlaceCar(cars, "Concept", "Concept Car", new(-50, 0, -45), 90, 30, 17);
            PlaceCar(cars, "Suv", "SUV", new(50, 0, -45), -90, 19, 9);
            PlaceCar(cars, "Hatchback", "Hatchback", new(62, 0, -45), -90, 19, 10);
            PlaceCar(cars, "Electric", "Electric Supercar", new(74, 0, -45), -90, 28, 16);
            PlaceCar(cars, "Ambulance", "Ambulance", new(-30, 0, -70), 90, 18, 7);
            PlaceCar(cars, "FireTruck", "Fire Truck", new(30, 0, -70), -90, 16, 6);
            PlaceCar(cars, "Van", "Delivery Van", new(-20, 0, 105), 90, 16, 7);
            PlaceCar(cars, "Pickup", "Pickup", new(10, 0, 105), 90, 19, 9);
        }

        // Without this, a car would stick to every wall it touches.
        static PhysicsMaterial SlipperyCar()
        {
            const string path = "Assets/Materials/Car.physicMaterial";
            var slip = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
            if (slip != null) return slip;
            slip = new PhysicsMaterial("Car") { dynamicFriction = 0.05f, staticFriction = 0.05f, bounciness = 0.1f, frictionCombine = PhysicsMaterialCombine.Minimum };
            AssetDatabase.CreateAsset(slip, path);
            return slip;
        }
    }
}
