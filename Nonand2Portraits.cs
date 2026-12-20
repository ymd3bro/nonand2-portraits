// Nonand2 Portraits
// BepInEx 6 (IL2CPP) plugin for the Steam game with app ID 3942480.
//
// Replaces the standing pictures of conversations with PNG files from a folder (this file), and shows
// your own Spine skeleton in place of a battle character (BattleSkins.cs).
//
// How the game shows a standing picture (found by reading the game's code):
//   - the Yarn command "char_creat <name> <body> <faces> ..." loads the prefab <name>, instantiates it and
//     adds a YarnCharacter component to it;
//   - every direct child of the prefab that has an Image is a "body"; every Image below a body is a "face"
//     that is drawn on top of it;
//   - YarnCharacter.ChangeBody(body) switches the visible body and YarnCharacter.ChangeFace(faces) the
//     visible faces ("faces" is one name or several, separated by commas).
//
// What this plugin does, after the game's own ChangeFace has run:
//   - looks up the character (the prefab name) in the mapping file;
//   - puts the mapped PNG into the visible body's Image, sized to the height of the picture it replaces;
//   - switches off the face Images of that body, because the PNG already has its face.
// One PNG per expression: the picture is chosen from the game's face name, by the mapping file or,
// without an entry, by a fixed rule (number -> n-th picture).
//
// Nothing of the game is written to: pictures are only changed in memory, and removing the entry (or the
// plugin) brings the game's own pictures back.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using UObject = UnityEngine.Object;

namespace Nonand2Portraits
{
    [BepInPlugin("nonand2.portraits", "Nonand2 Portraits", "0.2.0")]
    public class Plugin : BasePlugin
    {
        public override void Load()
        {
            Harmony harmony = new Harmony("nonand2.portraits");
            Portraits.Install(this, harmony, Config, Log);   // standing pictures of conversations (this file)
            Battle.Install(harmony, Config, Log);            // battle characters (BattleSkins.cs)
        }
    }

    // One "[name]" block of the mapping file.
    internal sealed class Section
    {
        public string Name = "";
        public string Set = "";
        public float Scale = 1f, X, Y;
        public readonly Dictionary<string, string> Faces = new Dictionary<string, string>(StringComparer.Ordinal);
    }

    // The PNG files of one picture set; index 0 is the default expression.
    internal sealed class ImageSet
    {
        public string Name = "";
        public readonly List<string> Labels = new List<string>();
        public readonly List<string> Paths = new List<string>();
    }

    internal sealed class Loaded
    {
        public string Path;
        public Texture2D Tex;
        public Sprite Sprite;
        public long Bytes;
        public int LastUsed;
    }

    // What a body Image looked like before its picture was replaced.
    internal sealed class BodyState
    {
        public Image Body;
        public Sprite OrigSprite;
        public Image.Type OrigType;
        public bool OrigPreserve;
        public Vector2 OrigSize, OrigPos;
        // where the game's picture really is inside its (mostly empty) canvas, relative to the canvas' pivot point
        public float Top, CenterX, Height;
        public readonly List<Image> Faces = new List<Image>();
        public bool Applied;
        public string Path = "";
    }

    internal sealed class CharState
    {
        public YarnCharacter Yc;
        public string Prefab = "";
        public string Face = "";
        public string BodyName = "";
        public Section Sec;
        public ImageSet Set;
        public int Index;
        public int Frame;
        public readonly Dictionary<IntPtr, BodyState> Bodies = new Dictionary<IntPtr, BodyState>();
    }

    public static class Portraits
    {
        static ManualLogSource _log;
        static ConfigEntry<bool> _cfgEnabled, _cfgMessages;
        static ConfigEntry<string> _cfgFolder, _cfgMapping, _cfgKeepBodies, _cfgReloadKey, _cfgTuneKey, _cfgPreviewKey;
        static ConfigEntry<int> _cfgCacheMb;

        static string _folder = "", _mappingPath = "";
        static KeyCode _reloadKey = KeyCode.F6, _tuneKey = KeyCode.F7, _previewKey = KeyCode.F8;
        static string[] _keepBodies = new string[0];

        static readonly List<Section> _sections = new List<Section>();
        static readonly Dictionary<string, Section> _byName = new Dictionary<string, Section>(StringComparer.OrdinalIgnoreCase);
        static readonly Dictionary<string, ImageSet> _sets = new Dictionary<string, ImageSet>(StringComparer.OrdinalIgnoreCase);
        static readonly Dictionary<string, Loaded> _cache = new Dictionary<string, Loaded>(StringComparer.OrdinalIgnoreCase);
        static readonly Dictionary<IntPtr, CharState> _chars = new Dictionary<IntPtr, CharState>();
        static readonly HashSet<string> _described = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        static readonly HashSet<string> _warned = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        static readonly Dictionary<string, int> _errors = new Dictionary<string, int>();
        static long _cacheBytes;

        static bool _keysOff, _tuning, _dirty;
        static float _dirtySince;
        static CharState _target;

        const string HeaderMark = "# ----";

        internal static void Install(BasePlugin plugin, Harmony harmony, ConfigFile cfg, ManualLogSource log)
        {
            _log = log;
            _cfgEnabled = cfg.Bind("General", "Enabled", true, "Replace standing pictures. false keeps the game's own pictures.");
            _cfgFolder = cfg.Bind("General", "ImageFolder", "",
                "Folder with the PNG files. Empty = BepInEx\\plugins\\Nonand2Portraits. A picture set <name> is <folder>\\<name>.png "
                + "plus, for expressions, <folder>\\expressions\\<name>\\*.png or <folder>\\<name>\\*.png (in name order).");
            _cfgMapping = cfg.Bind("General", "MappingFile", "",
                "Text file that says which game character gets which picture set. Empty = BepInEx\\config\\nonand2.portraits.txt.");
            _cfgKeepBodies = cfg.Bind("General", "KeepBodies", "CG",
                "Bodies whose name contains one of these words (comma separated) keep the game's picture, "
                + "unless the mapping file has a section for exactly that body ([Name/Body]).");
            _cfgCacheMb = cfg.Bind("General", "CacheMB", 768, "Memory for loaded pictures, in MB (128 to 8192). The oldest unused pictures are dropped above it.");
            _cfgMessages = cfg.Bind("General", "ShowMessages", true, "Show a short on-screen note when a key of this plugin is used.");
            _cfgReloadKey = cfg.Bind("Keys", "Reload", "F6", "Key that reads the mapping file again (Unity KeyCode name, None = off).");
            _cfgTuneKey = cfg.Bind("Keys", "Tuning", "F7",
                "Key that turns tuning mode on and off. In tuning mode: comma and period choose the picture for the current expression, "
                + "arrow keys move, PageUp/PageDown resize, Backspace forgets the choice for the current expression, Tab picks another character.");

            _cfgPreviewKey = cfg.Bind("Keys", "Preview", "F8",
                "Key that shows the next mapped character in the middle of the screen without a conversation, to check and tune it. "
                + "Press again for the next one; after the last one the preview goes away.");

            _folder = _cfgFolder.Value.Trim();
            if (_folder.Length == 0) _folder = Path.Combine(Paths.PluginPath, "Nonand2Portraits");
            _mappingPath = _cfgMapping.Value.Trim();
            if (_mappingPath.Length == 0) _mappingPath = Path.Combine(Paths.ConfigPath, "nonand2.portraits.txt");
            _reloadKey = ParseKey(_cfgReloadKey.Value, KeyCode.F6);
            _tuneKey = ParseKey(_cfgTuneKey.Value, KeyCode.F7);
            _previewKey = ParseKey(_cfgPreviewKey.Value, KeyCode.F8);
            List<string> keep = new List<string>();
            foreach (string w in _cfgKeepBodies.Value.Split(','))
                if (w.Trim().Length > 0) keep.Add(w.Trim());
            _keepBodies = keep.ToArray();

            try
            {
                if (!File.Exists(_mappingPath)) WriteTemplate();
                ReadMapping();
            }
            catch (Exception e) { _log.LogWarning("Could not read " + _mappingPath + ": " + e.Message); }

            int hooks = 0;
            hooks += Patch(harmony, typeof(YarnCharacter), "Awake", "AfterAwake") ? 1 : 0;
            hooks += Patch(harmony, typeof(YarnCharacter), "ChangeFace", "AfterChangeFace") ? 1 : 0;
            hooks += Patch(harmony, typeof(SceneController), "Update", "Tick") ? 1 : 0;

            int mapped = 0;
            foreach (Section s in _sections) if (s.Set.Length > 0) mapped++;
            _log.LogInfo("Ready. " + hooks + "/3 hooks. " + mapped + " mapped character(s) in " + _mappingPath
                + ". Pictures from " + _folder + (Directory.Exists(_folder) ? "" : " (folder not found)")
                + ". Reload key: " + _reloadKey + ", tuning key: " + _tuneKey + ", preview key: " + _previewKey + ".");
        }

        static bool Patch(Harmony harmony, Type type, string method, string postfix)
        {
            try
            {
                var target = AccessTools.DeclaredMethod(type, method);
                if (target == null)
                {
                    _log.LogWarning("Not found in this game version: " + type.Name + "." + method + ".");
                    return false;
                }
                harmony.Patch(target, null, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(Portraits), postfix)));
                return true;
            }
            catch (Exception e)
            {
                _log.LogWarning("Could not hook " + type.Name + "." + method + ": " + e.Message);
                return false;
            }
        }

        static KeyCode ParseKey(string text, KeyCode fallback)
        {
            KeyCode k;
            if (text != null && Enum.TryParse<KeyCode>(text.Trim(), true, out k)) return k;
            return fallback;
        }

        // Counts errors per feature and returns false once that feature should stop.
        static bool Failed(string feature, Exception e)
        {
            int n;
            _errors.TryGetValue(feature, out n);
            n++;
            _errors[feature] = n;
            if (n <= 3) _log.LogWarning(feature + " failed (" + n + "/3): " + e);
            return n < 3;
        }

        static bool Stopped(string feature)
        {
            int n;
            return _errors.TryGetValue(feature, out n) && n >= 3;
        }

        // ------------------------------------------------------------------ mapping file

        static void WriteTemplate()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_mappingPath));
            _sections.Clear();
            _byName.Clear();
            SaveMapping();
        }

        static string[] Header()
        {
            return new string[]
            {
                "# Nonand2 Portraits - 立ち絵の割り当て",
                "#",
                "# [ゲーム内のキャラ名]   そのキャラの立ち絵すべて",
                "# [キャラ名/体の名前]    その体（衣装・ポーズ）だけ",
                "# set = 画像セットの名前",
                "#     <画像フォルダ>\\<セット名>.png                基本の 1 枚",
                "#     <画像フォルダ>\\expressions\\<セット名>\\*.png   表情差分（名前順。<セット名>\\*.png でも可）",
                "# scale, x, y           大きさと位置（F7 の調整モードで変えると、ここに書き込まれます）",
                "# face.<ゲームの表情名> = <画像のラベル>   表情の対応（同じく調整モードで書き込まれます）",
                "#",
                "# キャラ名と体の名前は、そのキャラが会話に出たときに BepInEx\\LogOutput.log へ 1 回出ます。",
                "# 書き換えたら、ゲーム中に F6 で読み直せます。",
                "# このファイルは MOD が書き直します。下の線より上のコメントだけが残ります。",
                "#",
                "# 例:",
                "# [Lilith]",
                "# set = my_character",
                HeaderMark + "------------------------------------------------------------",
            };
        }

        static void ReadMapping()
        {
            _sections.Clear();
            _byName.Clear();
            _sets.Clear();
            _warned.Clear();
            if (!File.Exists(_mappingPath)) return;
            Section cur = null;
            int lineNo = 0;
            foreach (string raw in File.ReadAllLines(_mappingPath, Encoding.UTF8))
            {
                lineNo++;
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == '#' || line[0] == ';') continue;
                if (line[0] == '[' && line[line.Length - 1] == ']')
                {
                    string name = line.Substring(1, line.Length - 2).Trim();
                    if (name.Length == 0) { cur = null; continue; }
                    if (!_byName.TryGetValue(name, out cur))
                    {
                        cur = new Section { Name = name };
                        _sections.Add(cur);
                        _byName[name] = cur;
                    }
                    continue;
                }
                int eq = line.IndexOf('=');
                if (eq <= 0 || cur == null)
                {
                    _log.LogWarning(Path.GetFileName(_mappingPath) + " line " + lineNo + " is not understood: " + line);
                    continue;
                }
                string key = line.Substring(0, eq).Trim(), val = line.Substring(eq + 1).Trim();
                string low = key.ToLowerInvariant();
                float f;
                if (low == "set") cur.Set = val;
                else if (low == "scale") { if (Num(val, out f) && f > 0.01f) cur.Scale = Mathf.Clamp(f, 0.05f, 20f); }
                else if (low == "x") { if (Num(val, out f)) cur.X = f; }
                else if (low == "y") { if (Num(val, out f)) cur.Y = f; }
                else if (low.StartsWith("face.")) cur.Faces[key.Substring(5).Trim()] = val;
                else _log.LogWarning(Path.GetFileName(_mappingPath) + " line " + lineNo + ": unknown key '" + key + "'.");
            }
        }

        static bool Num(string s, out float f)
        {
            return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out f);
        }

        static string Str(float f)
        {
            return f.ToString("0.###", CultureInfo.InvariantCulture);
        }

        static void SaveMapping()
        {
            List<string> l = new List<string>();
            // keep the comment block the file starts with, if it still has its closing line
            string[] head = null;
            try
            {
                if (File.Exists(_mappingPath))
                {
                    List<string> old = new List<string>();
                    bool closed = false;
                    foreach (string raw in File.ReadAllLines(_mappingPath, Encoding.UTF8))
                    {
                        string t = raw.Trim();
                        if (t.Length > 0 && t[0] != '#') break;
                        old.Add(raw);
                        if (t.StartsWith(HeaderMark)) { closed = true; break; }
                    }
                    if (closed) head = old.ToArray();
                }
            }
            catch (Exception) { }
            l.AddRange(head ?? Header());
            foreach (Section s in _sections)
            {
                l.Add("");
                l.Add("[" + s.Name + "]");
                l.Add("set = " + s.Set);
                if (Math.Abs(s.Scale - 1f) > 0.0005f) l.Add("scale = " + Str(s.Scale));
                if (Math.Abs(s.X) > 0.0005f) l.Add("x = " + Str(s.X));
                if (Math.Abs(s.Y) > 0.0005f) l.Add("y = " + Str(s.Y));
                List<string> keys = new List<string>(s.Faces.Keys);
                keys.Sort(CompareFaceNames);
                foreach (string k in keys) l.Add("face." + k + " = " + s.Faces[k]);
            }
            File.WriteAllLines(_mappingPath, l.ToArray(), new UTF8Encoding(false));
        }

        static int CompareFaceNames(string a, string b)
        {
            int x, y;
            bool nx = int.TryParse(a, out x), ny = int.TryParse(b, out y);
            if (nx && ny) return x.CompareTo(y);
            if (nx != ny) return nx ? -1 : 1;
            return string.CompareOrdinal(a, b);
        }

        // The section for a body: [Name/Body] if there is one, else [Name].
        static Section Lookup(string prefab, string body, out bool exact)
        {
            Section s;
            exact = _byName.TryGetValue(prefab + "/" + body, out s);
            if (exact) return s;
            _byName.TryGetValue(prefab, out s);
            return s;
        }

        static bool KeepBody(string body)
        {
            foreach (string w in _keepBodies)
                if (body.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        // ------------------------------------------------------------------ picture sets

        static ImageSet FindSet(string name)
        {
            ImageSet set;
            if (_sets.TryGetValue(name, out set)) return set;
            set = null;
            try
            {
                if (name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 && name != "." && name != "..")
                {
                    List<string> files = new List<string>();
                    foreach (string dir in new string[] { Path.Combine(_folder, "expressions", name), Path.Combine(_folder, name) })
                    {
                        if (!Directory.Exists(dir)) continue;
                        files.AddRange(Directory.GetFiles(dir, "*.png"));
                        if (files.Count > 0) break;
                    }
                    files.Sort(StringComparer.OrdinalIgnoreCase);
                    if (files.Count == 0)
                    {
                        string one = Path.Combine(_folder, name + ".png");
                        if (File.Exists(one)) files.Add(one);
                    }
                    if (files.Count > 0)
                    {
                        set = new ImageSet { Name = name };
                        foreach (string f in files)
                        {
                            string label = Path.GetFileNameWithoutExtension(f);
                            if (label.Length > name.Length + 1 && label.StartsWith(name + "_", StringComparison.OrdinalIgnoreCase))
                                label = label.Substring(name.Length + 1);
                            set.Labels.Add(label);
                            set.Paths.Add(f);
                        }
                    }
                }
            }
            catch (Exception e) { _log.LogWarning("Picture set '" + name + "': " + e.Message); }
            if (set == null && _warned.Add(name))
                _log.LogWarning("Picture set '" + name + "' was not found in " + _folder + " (no " + name + ".png, expressions\\" + name + "\\*.png or " + name + "\\*.png).");
            _sets[name] = set;
            return set;
        }

        // Which picture of the set stands for a game face name.
        static int Pick(Section sec, ImageSet set, string face)
        {
            int n = set.Paths.Count;
            if (n <= 1) return 0;
            string label;
            if (sec.Faces.TryGetValue(face, out label))
            {
                for (int i = 0; i < n; i++)
                    if (string.Equals(set.Labels[i], label, StringComparison.OrdinalIgnoreCase)) return i;
            }
            return AutoPick(face, n);
        }

        // Without an entry: number -> n-th picture (wrapping around), "normal..." and "noface" -> the first,
        // any other name -> a picture fixed by the name.
        static int AutoPick(string face, int n)
        {
            string t = face ?? "";
            int comma = t.IndexOf(',');
            if (comma >= 0) t = t.Substring(0, comma);
            t = t.Trim().ToLowerInvariant();
            if (t.Length == 0 || t == "noface") return 0;
            int num;
            if (int.TryParse(t, NumberStyles.Integer, CultureInfo.InvariantCulture, out num)) return ((num % n) + n) % n;
            string word = t.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9');
            if (word == "normal" || word == "default") return 0;
            uint h = 2166136261;
            foreach (char c in t) { h ^= c; h *= 16777619; }
            return (int)(h % (uint)n);
        }

        static Sprite GetSprite(string path)
        {
            Loaded e;
            if (_cache.TryGetValue(path, out e))
            {
                if (e.Sprite != null && e.Tex != null) { e.LastUsed = Time.frameCount; return e.Sprite; }
                _cacheBytes -= e.Bytes;
                _cache.Remove(path);
            }
            byte[] data = File.ReadAllBytes(path);
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, true);
            tex.hideFlags = HideFlags.HideAndDontSave;
            if (!ImageConversion.LoadImage(tex, data, true))
            {
                UObject.Destroy(tex);
                throw new IOException("not a picture Unity can read: " + path);
            }
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Trilinear;
            Sprite sp = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            sp.hideFlags = HideFlags.HideAndDontSave;
            sp.name = Path.GetFileNameWithoutExtension(path);
            e = new Loaded { Path = path, Tex = tex, Sprite = sp, LastUsed = Time.frameCount, Bytes = (long)tex.width * tex.height * 16 / 3 };
            _cache[path] = e;
            _cacheBytes += e.Bytes;
            Trim();
            return sp;
        }

        static void Trim()
        {
            long budget = (long)Mathf.Clamp(_cfgCacheMb.Value, 128, 8192) * 1024 * 1024;
            while (_cacheBytes > budget)
            {
                Loaded oldest = null;
                foreach (Loaded e in _cache.Values)
                {
                    if (e.LastUsed >= Time.frameCount - 1 || InUse(e.Path)) continue;
                    if (oldest == null || e.LastUsed < oldest.LastUsed) oldest = e;
                }
                if (oldest == null) return;
                Drop(oldest);
            }
        }

        static void Drop(Loaded e)
        {
            _cache.Remove(e.Path);
            _cacheBytes -= e.Bytes;
            if (e.Sprite != null) UObject.Destroy(e.Sprite);
            if (e.Tex != null) UObject.Destroy(e.Tex);
        }

        static bool InUse(string path)
        {
            foreach (CharState st in _chars.Values)
            {
                if (st.Yc == null) continue;
                foreach (BodyState b in st.Bodies.Values)
                    if (b.Applied && b.Body != null && string.Equals(b.Path, path, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ hooks

        static string PrefabName(GameObject go)
        {
            string n = go.name ?? "";
            int i = n.IndexOf("(Clone)", StringComparison.Ordinal);
            if (i >= 0) n = n.Substring(0, i);
            return n.Trim();
        }

        // The component is added right after the prefab is instantiated, so the object still has the prefab's name here.
        public static void AfterAwake(YarnCharacter __instance)
        {
            if (Stopped("Portrait")) return;
            try
            {
                CharState st = new CharState { Yc = __instance, Prefab = PrefabName(__instance.gameObject) };
                _chars[__instance.Pointer] = st;
                if (_described.Add(st.Prefab)) Describe(st);
            }
            catch (Exception e) { Failed("Portrait", e); }
        }

        public static void AfterChangeFace(YarnCharacter __instance, string faceName)
        {
            if (Stopped("Portrait")) return;
            try
            {
                CharState st;
                if (!_chars.TryGetValue(__instance.Pointer, out st) || st.Yc == null)
                {
                    st = new CharState { Yc = __instance, Prefab = PrefabName(__instance.gameObject) };
                    _chars[__instance.Pointer] = st;
                }
                st.Face = faceName ?? "";
                st.Frame = Time.frameCount;
                Apply(st);
            }
            catch (Exception e) { Failed("Portrait", e); }
        }

        // One log line per character: the names to use in the mapping file and the size of the game's pictures.
        static void Describe(CharState st)
        {
            StringBuilder sb = new StringBuilder();
            Transform root = st.Yc.transform;
            int count = root.childCount;
            for (int i = 0; i < count; i++)
            {
                Transform c = root.GetChild(i);
                Image img = c.GetComponent<Image>();
                if (img == null) continue;
                RectTransform rt = img.rectTransform;
                int faces = c.GetComponentsInChildren<Image>(true).Length - 1;
                if (sb.Length > 0) sb.Append("; ");
                sb.Append("body '").Append(c.name).Append("' ").Append(rt.rect.width.ToString("0")).Append('x').Append(rt.rect.height.ToString("0"));
                sb.Append(" pivot ").Append(rt.pivot.x.ToString("0.##", CultureInfo.InvariantCulture)).Append(',').Append(rt.pivot.y.ToString("0.##", CultureInfo.InvariantCulture));
                sb.Append(" at ").Append(rt.anchoredPosition.x.ToString("0")).Append(',').Append(rt.anchoredPosition.y.ToString("0"));
                if (img.sprite != null) sb.Append(" sprite ").Append(img.sprite.rect.width.ToString("0")).Append('x').Append(img.sprite.rect.height.ToString("0"));
                Rect cr = Content(img);
                sb.Append(" drawn ").Append(cr.width.ToString("0")).Append('x').Append(cr.height.ToString("0")).Append(" top ").Append(cr.yMax.ToString("0")).Append(" centre x ").Append(cr.center.x.ToString("0"));
                sb.Append(", ").Append(faces).Append(" face(s)");
            }
            Section sec;
            _byName.TryGetValue(st.Prefab, out sec);
            _log.LogInfo("Character '" + st.Prefab + "'" + (sec != null && sec.Set.Length > 0 ? " -> '" + sec.Set + "'" : " (not mapped)") + ": " + sb);
        }

        static void Apply(CharState st)
        {
            YarnCharacter yc = st.Yc;
            Image body = yc.currentBody;
            if (body == null) return;
            st.BodyName = body.gameObject.name ?? "";

            BodyState bs;
            if (!st.Bodies.TryGetValue(body.Pointer, out bs))
            {
                RectTransform r = body.rectTransform;
                bs = new BodyState
                {
                    Body = body, OrigSprite = body.sprite, OrigType = body.type, OrigPreserve = body.preserveAspect,
                    OrigSize = r.sizeDelta, OrigPos = r.anchoredPosition,
                };
                Rect c = Content(body);
                bs.Top = c.yMax;
                bs.CenterX = c.center.x;
                bs.Height = c.height;
                foreach (Image f in body.GetComponentsInChildren<Image>(true))
                    if (f != null && f.Pointer != body.Pointer) bs.Faces.Add(f);
                st.Bodies[body.Pointer] = bs;
            }

            bool exact;
            Section sec = _cfgEnabled.Value ? Lookup(st.Prefab, st.BodyName, out exact) : null;
            exact = sec != null && _byName.ContainsKey(st.Prefab + "/" + st.BodyName);
            ImageSet set = null;
            if (sec != null && sec.Set.Length > 0 && (exact || !KeepBody(st.BodyName))) set = FindSet(sec.Set);
            if (set == null)
            {
                Restore(bs);
                st.Sec = null;
                st.Set = null;
                return;
            }

            int index = Pick(sec, set, st.Face);
            Sprite sp = GetSprite(set.Paths[index]);
            st.Sec = sec;
            st.Set = set;
            st.Index = index;

            body.sprite = sp;
            body.type = Image.Type.Simple;
            body.preserveAspect = false;
            RectTransform rt = body.rectTransform;
            // as tall as the game's picture, top edges and centres together; scale grows it downwards from the top
            float h = bs.Height * sec.Scale;
            float w = h * sp.rect.width / Mathf.Max(1f, sp.rect.height);
            rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, w);
            rt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, h);
            Vector2 pv = rt.pivot;
            rt.anchoredPosition = new Vector2(
                bs.OrigPos.x + bs.CenterX - (0.5f - pv.x) * w + sec.X,
                bs.OrigPos.y + bs.Top - (1f - pv.y) * h + sec.Y);
            foreach (Image f in bs.Faces)
                if (f != null) f.enabled = false;
            bs.Applied = true;
            bs.Path = set.Paths[index];
        }

        // The part of a body Image that is really drawn, in the Image's own coordinates (origin = its pivot point).
        // The game's pictures sit in big square canvases with empty margins; the sprite's outline tells where.
        static Rect Content(Image body)
        {
            RectTransform rt = body.rectTransform;
            Rect full = rt.rect;
            if (full.height < 1f || full.width < 1f)
            {
                float side = body.sprite != null ? body.sprite.rect.height : 1000f;
                full = new Rect(-side / 2f, -side / 2f, side, side);
            }
            try
            {
                Sprite sp = body.sprite;
                if (sp == null) return full;
                var vs = sp.vertices;
                if (vs == null || vs.Length < 3) return full;
                float ppu = sp.pixelsPerUnit;
                Vector2 pivot = sp.pivot;
                Rect sr = sp.rect;
                float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
                foreach (Vector2 v in vs)
                {
                    float px = v.x * ppu + pivot.x, py = v.y * ppu + pivot.y;
                    if (px < x0) x0 = px;
                    if (px > x1) x1 = px;
                    if (py < y0) y0 = py;
                    if (py > y1) y1 = py;
                }
                if (sr.width < 1f || sr.height < 1f || x1 - x0 < 1f || y1 - y0 < 1f) return full;
                float kx = full.width / sr.width, ky = full.height / sr.height;
                Rect r = new Rect(full.xMin + x0 * kx, full.yMin + y0 * ky, (x1 - x0) * kx, (y1 - y0) * ky);
                return r.height < 1f ? full : r;
            }
            catch (Exception) { return full; }
        }

        static void Restore(BodyState bs)
        {
            if (!bs.Applied) return;
            bs.Applied = false;
            bs.Path = "";
            if (bs.Body == null) return;
            bs.Body.sprite = bs.OrigSprite;
            bs.Body.type = bs.OrigType;
            bs.Body.preserveAspect = bs.OrigPreserve;
            RectTransform rt = bs.Body.rectTransform;
            rt.sizeDelta = bs.OrigSize;
            rt.anchoredPosition = bs.OrigPos;
            foreach (Image f in bs.Faces)
                if (f != null) f.enabled = true;
        }

        // Applies the mapping again to every character on screen (after a reload or a tuning key).
        static void ApplyAll()
        {
            foreach (CharState st in _chars.Values)
            {
                if (st.Yc == null) continue;
                try
                {
                    // bodies that are not the visible one go back to the game's picture; they are redone when shown
                    Image cur = st.Yc.currentBody;
                    foreach (BodyState b in st.Bodies.Values)
                        if (cur == null || b.Body == null || b.Body.Pointer != cur.Pointer) Restore(b);
                    Apply(st);
                }
                catch (Exception e) { if (!Failed("Portrait", e)) return; }
            }
        }

        static void Prune()
        {
            List<IntPtr> dead = null;
            foreach (KeyValuePair<IntPtr, CharState> p in _chars)
                if (p.Value.Yc == null) (dead ?? (dead = new List<IntPtr>())).Add(p.Key);
            if (dead == null) return;
            foreach (IntPtr k in dead) _chars.Remove(k);
            if (_target != null && _target.Yc == null) _target = null;
        }

        // ------------------------------------------------------------------ keys

        public static void Tick()
        {
            if (_keysOff) return;
            try
            {
                if ((Time.frameCount & 255) == 0) Prune();
                if (_reloadKey != KeyCode.None && Input.GetKeyDown(_reloadKey)) Reload();
                if (_tuneKey != KeyCode.None && Input.GetKeyDown(_tuneKey)) ToggleTuning();
                if (_previewKey != KeyCode.None && Input.GetKeyDown(_previewKey)) Preview();
                if (_tuning) TuningKeys();
                if (_dirty && Time.unscaledTime - _dirtySince > 0.6f) { _dirty = false; SaveMapping(); }
            }
            catch (Exception e)
            {
                if (!Failed("Keys", e)) _keysOff = true;
            }
        }

        static void Say(string text)
        {
            _log.LogInfo(text);
            if (!_cfgMessages.Value) return;
            try
            {
                ViewManager vm = ViewManager.Instance;
                if (vm != null) vm.Tips(text);
            }
            catch (Exception) { }
        }

        static void Reload()
        {
            if (_dirty) { _dirty = false; SaveMapping(); }
            ReadMapping();
            ApplyAll();
            int mapped = 0;
            foreach (Section s in _sections) if (s.Set.Length > 0) mapped++;
            Say("立ち絵の割り当てを読み直しました（" + mapped + " 件）");
        }

        static GameObject _preview;
        static int _previewIndex = -1;

        // Shows a mapped character the way a conversation would ("char_creat <name> 1 0 true 0,-1200 0.7"),
        // without starting one. Nothing of the game's state is touched; the object is removed on the next press.
        static void Preview()
        {
            if (_preview != null) { UObject.Destroy(_preview); _preview = null; }
            List<Section> list = new List<Section>();
            foreach (Section s in _sections)
                if (s.Set.Length > 0 && s.Name.IndexOf('/') < 0) list.Add(s);
            _previewIndex++;
            if (_previewIndex >= list.Count)
            {
                _previewIndex = -1;
                Say(list.Count == 0 ? "割り当てがまだありません（" + Path.GetFileName(_mappingPath) + "）" : "立ち絵のプレビューを終了しました");
                return;
            }
            Section sec = list[_previewIndex];
            DialogManager dm = DialogManager.Instance;
            RectTransform root = dm != null ? dm.characterRoot : null;
            if (root == null) { _previewIndex = -1; Say("いまはプレビューを出せません（会話用の画面がまだありません）"); return; }
            GameObject prefab = null;
            try { prefab = PrefabUtils.LoadYarnCharactor(sec.Name); } catch (Exception) { }
            if (prefab == null) { Say("[" + sec.Name + "] という名前のキャラはゲームにありません"); return; }
            GameObject go = UObject.Instantiate(prefab, root);
            YarnCharacter yc = go.AddComponent<YarnCharacter>();
            go.name = "N2_Preview";
            go.transform.localPosition = new Vector3(0f, -1200f, 0f);
            go.transform.localScale = new Vector3(0.7f, 0.7f, 1f);
            bool changed = yc.ChangeBody("1", TransEffect.None, 0f);
            yc.ChangeFace(changed, "0", TransEffect.None, 0f);
            yc.DOFade(0, 1, 0.2f, null);
            _preview = go;
            CharState st;
            if (_chars.TryGetValue(yc.Pointer, out st) && st.Sec != null && st.Set != null)
            {
                _target = st;
                Say("プレビュー " + (_previewIndex + 1) + "/" + list.Count + "：" + Where(st));
            }
            else Say("プレビュー " + (_previewIndex + 1) + "/" + list.Count + "：" + sec.Name + "（画像セット「" + sec.Set + "」が見つからないので元の絵です）");
        }

        static bool Live(CharState st)
        {
            return st != null && st.Yc != null && st.Sec != null && st.Set != null && st.Yc.gameObject.activeInHierarchy;
        }

        static CharState Target()
        {
            if (Live(_target)) return _target;
            _target = null;
            foreach (CharState st in _chars.Values)
                if (Live(st) && (_target == null || st.Frame > _target.Frame)) _target = st;
            return _target;
        }

        static string Where(CharState st)
        {
            return st.Prefab + "（体 " + st.BodyName + "・表情 " + st.Face + "）→ " + st.Set.Name + " の " + st.Set.Labels[st.Index]
                + "（" + (st.Index + 1) + "/" + st.Set.Paths.Count + "）";
        }

        static void ToggleTuning()
        {
            _tuning = !_tuning;
            if (!_tuning)
            {
                if (_dirty) { _dirty = false; SaveMapping(); }
                Say("立ち絵の調整モード OFF");
                return;
            }
            CharState st = Target();
            Say(st == null
                ? "立ち絵の調整モード ON（差し替え中のキャラが画面にいません）"
                : "立ち絵の調整モード ON：" + Where(st) + "　, . 表情　矢印 位置　PageUp/Down 大きさ　Tab 対象　F7 終了");
        }

        static void Touch()
        {
            _dirty = true;
            _dirtySince = Time.unscaledTime;
        }

        static void TuningKeys()
        {
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                List<CharState> live = new List<CharState>();
                foreach (CharState s in _chars.Values) if (Live(s)) live.Add(s);
                if (live.Count == 0) { Say("差し替え中のキャラが画面にいません"); return; }
                int i = live.IndexOf(Target());
                _target = live[(i + 1) % live.Count];
                Say("調整の対象：" + Where(_target));
                return;
            }
            CharState st = Target();
            if (st == null) return;
            Section sec = st.Sec;

            int step = (Input.GetKeyDown(KeyCode.Period) || Input.GetKeyDown(KeyCode.RightBracket) ? 1 : 0) - (Input.GetKeyDown(KeyCode.Comma) || Input.GetKeyDown(KeyCode.LeftBracket) ? 1 : 0);
            if (step != 0 && st.Set.Paths.Count > 1)
            {
                int n = st.Set.Paths.Count;
                int index = ((st.Index + step) % n + n) % n;
                sec.Faces[st.Face] = st.Set.Labels[index];
                Touch();
                ApplyAll();
                Say(Where(st));
                return;
            }
            if (Input.GetKeyDown(KeyCode.Backspace))
            {
                if (sec.Faces.Remove(st.Face)) Touch();
                ApplyAll();
                Say("自動に戻しました：" + Where(st));
                return;
            }

            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            float fast = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? 4f : 1f;
            float dx = (Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
            float dy = (Input.GetKey(KeyCode.UpArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
            float ds = (Input.GetKey(KeyCode.PageUp) ? 1f : 0f) - (Input.GetKey(KeyCode.PageDown) ? 1f : 0f);
            if (dx != 0f || dy != 0f || ds != 0f)
            {
                sec.X += dx * 400f * fast * dt;
                sec.Y += dy * 400f * fast * dt;
                sec.Scale = Mathf.Clamp(sec.Scale * (1f + ds * 0.5f * fast * dt), 0.05f, 20f);
                Touch();
                ApplyAll();
            }
            bool released = Input.GetKeyUp(KeyCode.RightArrow) || Input.GetKeyUp(KeyCode.LeftArrow) || Input.GetKeyUp(KeyCode.UpArrow)
                || Input.GetKeyUp(KeyCode.DownArrow) || Input.GetKeyUp(KeyCode.PageUp) || Input.GetKeyUp(KeyCode.PageDown);
            if (released)
                Say(st.Prefab + "：大きさ " + Str(sec.Scale) + "　位置 " + sec.X.ToString("0") + ", " + sec.Y.ToString("0"));
        }
    }
}
