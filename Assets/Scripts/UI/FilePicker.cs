using System;
using System.Runtime.InteropServices;

namespace OverclockMall
{
    /// <summary>The normal Windows window to choose a file. Unity has none for finished games.</summary>
    public static class FilePicker
    {
        const int LongPath = 4096;
        const int Explorer = 0x80000, MustExist = 0x1000, KeepFolder = 0x8, NoReadOnly = 0x4;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        class Question
        {
            public int size;
            public IntPtr owner, instance;
            public string filter;
            public IntPtr customFilter;
            public int customFilterLength, filterIndex;
            public IntPtr file;
            public int fileLength;
            public IntPtr fileTitle;
            public int fileTitleLength;
            public string folder, title;
            public int flags;
            public short fileOffset, extensionOffset;
            public string extension;
            public IntPtr data, hook, template, reserved;
            public int reservedNumber, moreFlags;
        }

        [DllImport("comdlg32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetOpenFileNameW")] static extern bool GetOpenFileName([In, Out] Question question);
        [DllImport("user32.dll")] static extern IntPtr GetActiveWindow();

        /// <summary>The path of the file, or null if you closed the window. The game waits until then.</summary>
        /// <param name="endings">For example "*.glb;*.vrm"</param>
        public static string Ask(string title, string kind, string endings)
        {
            if (UnityEngine.Application.platform is not (UnityEngine.RuntimePlatform.WindowsPlayer or UnityEngine.RuntimePlatform.WindowsEditor)) return null;
            var place = Marshal.AllocHGlobal(LongPath * 2);
            try
            {
                Marshal.WriteInt16(place, 0); // an empty name
                var question = new Question
                {
                    size = Marshal.SizeOf<Question>(), owner = GetActiveWindow(), filter = $"{kind}\0{endings}\0\0", filterIndex = 1, file = place, fileLength = LongPath,
                    title = title, flags = Explorer | MustExist | KeepFolder | NoReadOnly
                };
                return GetOpenFileName(question) ? Marshal.PtrToStringUni(place) : null;
            }
            finally
            {
                Marshal.FreeHGlobal(place);
            }
        }
    }
}
