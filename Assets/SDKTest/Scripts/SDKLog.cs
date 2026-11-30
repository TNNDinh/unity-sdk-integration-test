using System;
using System.Collections.Generic;
using UnityEngine;

namespace SDKTest
{
    /// <summary>Log dùng chung: in ra Console và đẩy lên panel log trên màn hình.</summary>
    public static class SDKLog
    {
        public const int MaxLines = 60;
        static readonly List<string> lines = new List<string>();
        public static event Action Changed;

        public static IReadOnlyList<string> Lines => lines;

        public static void Info(string tag, string msg) => Add(tag, msg, "#E6E6E6");
        public static void Ok(string tag, string msg) => Add(tag, msg, "#7CFC9A");
        public static void Error(string tag, string msg) => Add(tag, msg, "#FF7B7B");

        static void Add(string tag, string msg, string color)
        {
            string line = $"[{DateTime.Now:HH:mm:ss}] [{tag}] {msg}";
            if (color == "#FF7B7B") Debug.LogWarning(line); else Debug.Log(line);

            lines.Add($"<color={color}>{Escape(line)}</color>");
            if (lines.Count > MaxLines) lines.RemoveAt(0);
            Changed?.Invoke();
        }

        public static void Clear()
        {
            lines.Clear();
            Changed?.Invoke();
        }

        static string Escape(string s) => s.Replace("<", "‹").Replace(">", "›");
    }

    public enum SdkState { NotStarted, Initializing, Ready, Failed }
}
