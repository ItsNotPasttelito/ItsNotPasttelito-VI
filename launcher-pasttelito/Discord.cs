// ItsNotPasttelito VI - Discord Rich Presence: "Playing ItsNotPasttelito VI" on the person's profile,
// with what they are doing (in the menu, making shaders, in the game), the logo and a button to the
// repository. It talks to the Discord app on this PC through its local pipe (\\.\pipe\discord-ipc-N,
// Discord's documented IPC: frames of [opcode][length][JSON]); nothing is downloaded, no token is used.
// Without Discord open nothing happens; it tries again now and then on a thread of its own.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace Pasttelito
{
    public sealed class DiscordPresence : IDisposable
    {
        /// The Discord application "ItsNotPasttelito VI" (its public Application ID).
        public const string AppId = "1576035704725569606";

        /// The logo: the Discord application's own icon (General Information → App Icon), from Discord's CDN
        /// (Rich Presence takes an https image). If the icon is changed there, its hash here changes too.
        public const string Logo = "https://cdn.discordapp.com/app-icons/" + AppId + "/286817451eb852f34e26835f3c3ac788.png?size=512";

        readonly object gate = new object();
        readonly AutoResetEvent wake = new AutoResetEvent(false);
        readonly JavaScriptSerializer json = new JavaScriptSerializer();
        Dictionary<string, object> wanted; // null: nothing shown
        bool dirty, stop;
        Thread thread;

        /// What the last answer from Discord said (for checking).
        public string LastReply = "";
        public bool Connected;

        public void Start()
        {
            if (thread != null) return;
            thread = new Thread(Run) { IsBackground = true, Name = "discord-presence" };
            thread.Start();
        }

        /// The activity to show (null: none). Sent at once if Discord is there, else when it comes.
        public void Show(Dictionary<string, object> activity)
        {
            lock (gate) { wanted = activity; dirty = true; }
            wake.Set();
        }

        /// The activity, as Discord wants it. `startedUtc`: shows the time played.
        public static Dictionary<string, object> Activity(string details, string state, DateTime? startedUtc)
        {
            var a = new Dictionary<string, object>();
            a["type"] = 0; // "Playing"
            if (!string.IsNullOrEmpty(details)) a["details"] = Fit(details);
            if (!string.IsNullOrEmpty(state)) a["state"] = Fit(state);
            if (startedUtc.HasValue)
                a["timestamps"] = new Dictionary<string, object> { { "start", (long)(startedUtc.Value - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds } };
            a["assets"] = new Dictionary<string, object> { { "large_image", Logo }, { "large_text", "ItsNotPasttelito VI" } };
            string repo = BuildInfo.Repo.Length > 0 ? BuildInfo.Repo : "ItsNotPasttelito/ItsNotPasttelito-VI";
            a["buttons"] = new object[] { new Dictionary<string, object> { { "label", "Repo GitHub" }, { "url", "https://github.com/" + repo } } };
            return a;
        }

        static string Fit(string s)
        {
            // Discord: 2 to 128 characters.
            if (s.Length > 128) s = s.Substring(0, 127) + "…";
            return s.Length < 2 ? s + " " : s;
        }

        void Run()
        {
            NamedPipeClientStream pipe = null;
            while (true)
            {
                bool stopping;
                lock (gate) stopping = stop;
                try
                {
                    if (pipe == null && !stopping)
                    {
                        pipe = Connect();
                        if (pipe != null) lock (gate) dirty = true;
                    }
                    if (pipe != null)
                    {
                        Dictionary<string, object> a; bool d;
                        lock (gate) { a = stopping ? null : wanted; d = dirty || stopping; dirty = false; }
                        if (d) Send(pipe, a);
                    }
                }
                catch (Exception)
                {
                    Close(ref pipe);
                    lock (gate) dirty = true;
                }
                if (stopping) break;
                wake.WaitOne(pipe == null ? 20000 : 60000);
            }
            Close(ref pipe);
        }

        NamedPipeClientStream Connect()
        {
            for (int i = 0; i < 10; i++)
            {
                var p = new NamedPipeClientStream(".", "discord-ipc-" + i, PipeDirection.InOut, PipeOptions.None);
                try
                {
                    p.Connect(250);
                    Write(p, 0, new Dictionary<string, object> { { "v", 1 }, { "client_id", AppId } });
                    LastReply = Read(p); // READY (or an error, and then Discord closes the pipe)
                    if (LastReply.IndexOf("\"READY\"", StringComparison.Ordinal) < 0) { p.Dispose(); continue; }
                    Connected = true;
                    return p;
                }
                catch (Exception) { p.Dispose(); }
            }
            return null;
        }

        void Send(NamedPipeClientStream p, Dictionary<string, object> activity)
        {
            var args = new Dictionary<string, object> { { "pid", Process.GetCurrentProcess().Id }, { "activity", activity } };
            Write(p, 1, new Dictionary<string, object> { { "cmd", "SET_ACTIVITY" }, { "args", args }, { "nonce", Guid.NewGuid().ToString() } });
            LastReply = Read(p);
        }

        void Write(Stream p, int op, object body)
        {
            byte[] data = Encoding.UTF8.GetBytes(json.Serialize(body));
            var frame = new byte[8 + data.Length];
            BitConverter.GetBytes(op).CopyTo(frame, 0);
            BitConverter.GetBytes(data.Length).CopyTo(frame, 4);
            data.CopyTo(frame, 8);
            p.Write(frame, 0, frame.Length);
            p.Flush();
        }

        static string Read(Stream p)
        {
            byte[] head = ReadAll(p, 8);
            int len = BitConverter.ToInt32(head, 4);
            if (len < 0 || len > 1 << 20) throw new IOException("discord: frame of " + len);
            return Encoding.UTF8.GetString(ReadAll(p, len));
        }

        static byte[] ReadAll(Stream p, int n)
        {
            var b = new byte[n];
            int at = 0;
            while (at < n)
            {
                int got = p.Read(b, at, n - at);
                if (got <= 0) throw new IOException("discord: closed");
                at += got;
            }
            return b;
        }

        void Close(ref NamedPipeClientStream pipe)
        {
            Connected = false;
            if (pipe == null) return;
            try { pipe.Dispose(); } catch (Exception) { }
            pipe = null;
        }

        /// Clears what is shown and lets go of Discord (at most a second or so).
        public void Dispose()
        {
            lock (gate) stop = true;
            wake.Set();
            if (thread != null) thread.Join(1500);
            thread = null;
        }
    }
}
