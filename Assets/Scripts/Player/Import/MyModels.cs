using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using GLTFast;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// Your own 3D models. A file you choose is copied into the game's folder, so it still works when you move or
    /// delete the original. Every file is read only once, even if several characters wear it.
    /// </summary>
    public static partial class MyModels
    {
        const string Key = "myModel";
        public const long LargestFile = 200L << 20; // bytes

        [AutoStaticsCleanup] static Dictionary<string, Task<GltfImport>> open = new();

        public static string Folder => Path.Combine(Application.persistentDataPath, "MyModels");
        public static string[] Names => Directory.Exists(Folder) ? Directory.GetFiles(Folder).Where(IsModel).Select(Path.GetFileName).OrderBy(n => n).ToArray() : Array.Empty<string>();
        static bool IsModel(string file) => Path.GetExtension(file).ToLowerInvariant() is ".glb" or ".vrm";

        /// <summary>The model you wear, or "" for the cyborg.</summary>
        public static string Current
        {
            get => PlayerPrefs.GetString(Key, "");
            set => PlayerPrefs.SetString(Key, value);
        }

        /// <summary>Copies a file into the game. Answers with its name, or throws an exception that says what is wrong.</summary>
        public static string Add(string file)
        {
            if (!IsModel(file)) throw new InvalidDataException("ONLY GLB AND VRM FILES WORK");
            if (new FileInfo(file).Length > LargestFile) throw new InvalidDataException("THE FILE IS LARGER THAN 200 MB");
            Directory.CreateDirectory(Folder);
            // Another file with the same name must not be replaced.
            string name = Path.GetFileName(file), start = Path.GetFileNameWithoutExtension(file);
            for (int i = 2; File.Exists(Path.Combine(Folder, name)); i++) name = $"{start} {i}{Path.GetExtension(file)}";
            File.Copy(file, Path.Combine(Folder, name));
            return name;
        }

        /// <summary>Null if the file can't be read.</summary>
        public static async Task<GltfImport> Open(string name)
        {
            if (!open.TryGetValue(name, out var task)) open[name] = task = Read(Path.Combine(Folder, name));
            var file = await task;
            if (file == null) open.Remove(name);
            return file;
        }

        static async Task<GltfImport> Read(string path)
        {
            if (!File.Exists(path)) return null;
            var file = new GltfImport(materialGenerator: new ModelPaint());
            var settings = new ImportSettings { AnimationMethod = AnimationMethod.None, GenerateMipMaps = true, AnisotropicFilterLevel = 4 };
            if (await file.LoadFile(path, null, settings)) return file;
            file.Dispose();
            return null;
        }
    }
}
