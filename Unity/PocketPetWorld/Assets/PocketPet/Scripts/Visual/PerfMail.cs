using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace PocketPet
{
    /// Sends the new lines of perf.txt to a private inbox (Tools/perflog) every few minutes, so nobody has to dig the
    /// file out of the Files app. Speed, memory, heat, the phone's model and the place in the game go out; the
    /// save, names and anything about the player's things stay on the phone. Lines that couldn't go (no signal, or
    /// the phone closed the game) go out next time. Only on a phone, and in the one test tour that tries it (drive, tours.yml).
    public class PerfMail
    {
        const string Inbox = "https://pocket-life-logs.vercel.app/api/log";
        const string SentKey = "perfMailSent", PhoneKey = "perfMailPhone";
        const float Every = 180; const int Most = 200000;

        readonly string file; readonly int build;
        UnityWebRequest on; long upTo; float next = 25, wait = Every;

        public PerfMail(string file, int build) { this.file = file; this.build = build; }

        /// How far into perf.txt has been sent.
        static int Sent { get => PlayerPrefs.GetInt(SentKey, 0); set => PlayerPrefs.SetInt(SentKey, value); }

        /// The file starts over, so counting does too.
        public static void StartOver() => Sent = 0;

        /// A number made up once on this phone, so two phones of one model can be told apart.
        static string Phone
        {
            get
            {
                string id = PlayerPrefs.GetString(PhoneKey, "");
                if (id == "") PlayerPrefs.SetString(PhoneKey, id = Guid.NewGuid().ToString("N").Substring(0, 8));
                string model = new string(SystemInfo.deviceModel.Where(c => c < 128 && char.IsLetterOrDigit(c) || c == ',').Take(24).ToArray());
                return (model == "" ? "phone" : model) + "-" + id;
            }
        }

        public void Tick(float dt)
        {
            if (on != null)
            {
                if (!on.isDone) return;
                bool ok = on.result == UnityWebRequest.Result.Success;
                on.Dispose(); on = null;
                if (ok) { Sent = (int)upTo; wait = Every; } else wait = Mathf.Min(wait * 2, 1800);
                next = wait;
                return;
            }
            if ((next -= dt) > 0) return;
            next = wait;
            if (Application.internetReachability != NetworkReachability.NotReachable) Send();
        }

        void Send()
        {
            try
            {
                string text;
                using (var f = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    long from = Sent; if (from > f.Length) from = 0;
                    var bytes = new byte[(int)Math.Min(f.Length - from, Most)];
                    f.Position = from;
                    int n = 0, got; while (n < bytes.Length && (got = f.Read(bytes, n, bytes.Length - n)) > 0) n += got;
                    while (n > 0 && bytes[n - 1] != '\n') n--;      // whole lines only
                    if (n == 0) return;
                    upTo = from + n;
                    text = Encoding.UTF8.GetString(bytes, 0, n);
                    // What's in your pockets is nobody's business.
                    text = string.Join("\n", text.Split('\n').Where(l => !l.StartsWith("WEAPONS")));
                    if (text.Trim() == "") { Sent = (int)upTo; return; }
                    on = new UnityWebRequest($"{Inbox}?build={build}&phone={UnityWebRequest.EscapeURL(Phone)}&from={from}", "POST")
                    {
                        uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(text)) { contentType = "text/plain" },
                        timeout = 20,
                    };
                }
                on.SendWebRequest();
            }
            catch (Exception) { on?.Dispose(); on = null; }
        }
    }
}
