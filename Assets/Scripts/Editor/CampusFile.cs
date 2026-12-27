using System;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Text;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Rendering;

namespace OverclockMall.EditorTools
{
    /// <summary>
    /// Reads Assets/Data/Campus.bytes: all shapes of the campus, packed. First a list (JSON) that says what
    /// there is, then the corners of every mesh, one after the other.
    /// </summary>
    public class CampusFile
    {
        public class Piece { public string zone, mat, tile; public int verts, indices; }
        public class Block { public float[] at, size; public string color; }
        /// <summary>All chairs of one kind on one floor. "at" has four numbers for each: x, y, z and how it is turned.</summary>
        public class Things { public string zone, type; public float[] at; public string[] colors; }
        public class Surface { public float[] pts, y; }
        public class Room { public string name, building, title, note; public int level; public float[] pts, at; public float y, h, turn; }
        public class Door { public string zone, color; public float[] at, mid; public float turn, w, h; public int dir; }

        public Piece[] meshes;
        public System.Collections.Generic.Dictionary<string, Block[]> kinds;
        public System.Collections.Generic.Dictionary<string, float[][]> people;
        public Things[] things;
        /// <summary>x, z, half width, half depth, turn, bottom, top, and what it is: 1 furniture, 2 tree, 3 railing.</summary>
        public float[][] colliders;
        public Surface[] surfaces;
        public Room[] rooms;
        public Door[] doors;
        /// <summary>x, z, size (below zero: a bush), chance.</summary>
        public float[][] trees;
        public float[][] lawns, jets;

        byte[] bytes;
        int next;

        [StructLayout(LayoutKind.Sequential)]
        struct Corner { public Vector3 position; public uint normal; public uint color; public Vector2 uv; }

        public static CampusFile Read(string path)
        {
            using var packed = new DeflateStream(File.OpenRead(path), CompressionMode.Decompress);
            using var all = new MemoryStream();
            packed.CopyTo(all);
            var bytes = all.ToArray();
            int length = BitConverter.ToInt32(bytes, 0);
            var file = JsonConvert.DeserializeObject<CampusFile>(Encoding.UTF8.GetString(bytes, 4, length));
            (file.bytes, file.next) = (bytes, 4 + length);
            return file;
        }

        /// <summary>The meshes lie in the file in the same order as in the list, so take them in this order.</summary>
        public Mesh Next(Piece piece)
        {
            int n = piece.verts, p = next, normal = p + n * 12, uv = normal + n * 4, color = uv + n * 8, index = color + n * 4;
            var corners = new Corner[n];
            for (int i = 0; i < n; i++)
                corners[i] = new Corner
                {
                    position = new(BitConverter.ToSingle(bytes, p + i * 12), BitConverter.ToSingle(bytes, p + i * 12 + 4), BitConverter.ToSingle(bytes, p + i * 12 + 8)),
                    normal = BitConverter.ToUInt32(bytes, normal + i * 4),
                    uv = new(BitConverter.ToSingle(bytes, uv + i * 8), BitConverter.ToSingle(bytes, uv + i * 8 + 4)),
                    color = BitConverter.ToUInt32(bytes, color + i * 4)
                };
            var indices = new int[piece.indices];
            Buffer.BlockCopy(bytes, index, indices, 0, indices.Length * 4);
            next = index + indices.Length * 4;
            // z was mirrored on the way from the browser, and a mirror turns every triangle inside out: turn them back.
            for (int i = 0; i < indices.Length; i += 3) (indices[i + 1], indices[i + 2]) = (indices[i + 2], indices[i + 1]);

            var mesh = new Mesh { name = $"Campus {piece.zone} {piece.mat} {piece.tile}".TrimEnd() };
            // Small numbers where they are enough: half the size of a normal mesh.
            mesh.SetVertexBufferParams(n, new VertexAttributeDescriptor(VertexAttribute.Position), new(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4),
                new(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2));
            mesh.SetVertexBufferData(corners, 0, 0, n);
            if (n > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
