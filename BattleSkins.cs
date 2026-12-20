// Nonand2 Portraits, battle part: shows your own Spine 4.1 skeleton in place of a battle character.
//
// The game's own skeleton keeps running (its events and "animation finished" callbacks drive the battle),
// it is only not drawn. Your skeleton is a child object that copies what the game's one is doing:
// which animation, loop or not, colour, drawing order.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Spine.Unity;
using UnityEngine;
using UObject = UnityEngine.Object;

namespace Nonand2Portraits
{
    class BattleSection
    {
        public string Key = "";
        public string Skin = "";
        public float Scale = 1f, X, Y;
        public bool Flip;
        public List<KeyValuePair<string, string>> Anims = new List<KeyValuePair<string, string>>();
    }

    // one folder of Spine data, loaded
    class SkinSet
    {
        public string Name, Error, Version = "";
        public SkeletonDataAsset Asset;
        public SpineAtlasAsset Atlas;
        public Spine.SkeletonData Data;
        public List<Material> Materials = new List<Material>();
        public List<Texture2D> Textures = new List<Texture2D>();
        public List<string> Anims = new List<string>();
        public float Height;   // world height of the setup pose (data units x load scale)
    }

    class Rig
    {
        public ActorController Actor;
        public bool Done;              // nothing (more) to do for this actor
        public bool Test;
        public int Id, Tries, Calls;
        public SkeletonAnimation Orig, Sa;
        public MeshRenderer OrigR, R;
        public GameObject Go;
        public BattleSection Sec;
        public SkinSet Skin;
        public IntPtr Entry;
        public string Anim = "";
        public float Time;
        public Dictionary<string, string> Map = new Dictionary<string, string>();
    }

    static class Battle
    {
        const float LoadScale = 0.01f;

        static ConfigEntry<bool> _cfgEnabled, _cfgMatchLength, _cfgMirrorColor, _cfgShowMessages;
        static ConfigEntry<string> _cfgFolder, _cfgMapping, _cfgPremultiply, _cfgReloadKey, _cfgTest;
        static ConfigEntry<float> _cfgMix;

        static string _folder = "", _mappingPath = "";
        static KeyCode _reloadKey = KeyCode.F9;
        static readonly List<BattleSection> _sections = new List<BattleSection>();
        static readonly Dictionary<string, SkinSet> _skins = new Dictionary<string, SkinSet>(StringComparer.OrdinalIgnoreCase);
        static readonly Dictionary<IntPtr, Rig> _rigs = new Dictionary<IntPtr, Rig>();
        static readonly HashSet<string> _logged = new HashSet<string>();
        static readonly Dictionary<string, int> _fails = new Dictionary<string, int>();
        static int _ticks;
        static bool _checked;

        // ------------------------------------------------------------------ setup

        static ManualLogSource _log;
        static void Info(string s) { _log.LogInfo("Battle: " + s); }
        static void Warn(string s) { _log.LogWarning("Battle: " + s); }

        internal static void Install(Harmony harmony, ConfigFile cfg, ManualLogSource log)
        {
            _log = log;
            Init(cfg);
            int ok = Patch(harmony, typeof(ActorController), "Update", "AfterActorUpdate")
                + Patch(harmony, typeof(SceneController), "Update", "Tick");
            Info("Ready. " + ok + "/2 hooks. " + Summary());
        }

        static int Patch(Harmony harmony, Type type, string method, string postfix)
        {
            try
            {
                var target = AccessTools.DeclaredMethod(type, method);
                if (target == null) { Warn("Not found in this game version: " + type.Name + "." + method + "."); return 0; }
                harmony.Patch(target, null, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(Battle), postfix)));
                return 1;
            }
            catch (Exception e)
            {
                Warn("Could not hook " + type.Name + "." + method + ": " + e.Message);
                return 0;
            }
        }

        static void Init(ConfigFile cfg)
        {
            _cfgEnabled = cfg.Bind("Battle", "Enabled", true, "Replace battle characters. false shows the game's own battle characters again.");
            _cfgFolder = cfg.Bind("Battle", "SkinFolder", "",
                "Folder that holds one sub-folder per skin (each with an .atlas file, a .json or .skel file and the PNG pages). "
                + "Empty = BepInEx\\plugins\\Nonand2Portraits\\battle.");
            _cfgMapping = cfg.Bind("Battle", "MappingFile", "",
                "Text file that says which battle character uses which skin. Empty = BepInEx\\config\\nonand2.portraits.battle.txt.");
            _cfgMatchLength = cfg.Bind("Battle", "MatchLength", true,
                "Play a non-looping animation of your skeleton faster or slower so that it takes as long as the game's own animation "
                + "(the game times damage and the end of a move by its own animation).");
            _cfgMirrorColor = cfg.Bind("Battle", "MirrorColor", true,
                "Copy the colour and transparency the game gives its own skeleton (dimming, fading out) to yours.");
            _cfgMix = cfg.Bind("Battle", "Mix", 0.1f, "Seconds of blending between two animations of your skeleton. 0 = switch at once.");
            _cfgPremultiply = cfg.Bind("Battle", "Premultiply", "Auto",
                "Auto, Yes or No: multiply the colours of the PNG by its alpha when loading. Auto = yes unless the atlas says pma:true "
                + "or the game's material takes straight alpha. Change it if edges look dark (use No) or have a bright fringe (use Yes).");
            _cfgShowMessages = cfg.Bind("General", "ShowMessages", true, "Show a short on-screen note when a key of this plugin is used.");
            _cfgReloadKey = cfg.Bind("Keys", "BattleReload", "F9", "Key that reads the battle mapping file and the skin files again (Unity KeyCode name, None = off).");
            _cfgTest = cfg.Bind("Battle", "TestActors", "",
                "For checking a skin without a battle: character IDs separated by commas (for example 1001,2001). A few seconds after the title "
                + "screen appears those characters are created off-screen, played through Idle, a skill, Damaged and Die, and pictures are saved "
                + "to BepInEx\\portraits-battle-test-*.png. Leave empty for normal play.");

            _folder = _cfgFolder.Value.Trim();
            if (_folder.Length == 0) _folder = Path.Combine(Path.Combine(Paths.PluginPath, "Nonand2Portraits"), "battle");
            _mappingPath = _cfgMapping.Value.Trim();
            if (_mappingPath.Length == 0) _mappingPath = Path.Combine(Paths.ConfigPath, "nonand2.portraits.battle.txt");
            KeyCode k;
            if (Enum.TryParse(_cfgReloadKey.Value.Trim(), true, out k)) _reloadKey = k;
            try
            {
                if (!File.Exists(_mappingPath)) WriteTemplate();
                ReadMapping();
            }
            catch (Exception e) { Warn("Mapping file: " + e.Message); }
        }

        public static string Summary()
        {
            int n = 0;
            foreach (BattleSection s in _sections) if (s.Skin.Length > 0) n++;
            return n + " mapped entr" + (n == 1 ? "y" : "ies") + " in " + _mappingPath + ". Skins from " + _folder + ". Reload key: " + _reloadKey + ".";
        }

        static void WriteTemplate()
        {
            string[] lines =
            {
                "# Nonand2 Portraits: 戦闘キャラの差し替え（戦闘スキン）",
                "#",
                "# [キャラID]         その ID のキャラを差し替えます（ID は README の一覧か、BepInEx\\LogOutput.log の",
                "#                    「Actor 1001 ...」の行で分かります）",
                "# [ally] / [enemy]   ID で指定していない味方 / 敵すべて",
                "#",
                "#   skin  = フォルダ名      スキンフォルダの中の、Spine データが入ったフォルダの名前",
                "#   scale = 1               大きさ（1 = 元のキャラと同じ高さ）",
                "#   x = 0 / y = 0           位置のずれ（元のキャラの高さを 1 とした割合。y = 0.1 で 1 割ぶん上へ）",
                "#   flip  = false           true で左右を反転",
                "#   anim.<ゲームのアニメ名> = <自分のアニメ名>    例: anim.Skill* = attack   （* は「～で始まる」）",
                "#",
                "# ゲームのアニメ名: Idle / Ready / Damaged / Die / Guard / Skill＋番号",
                "# 書き換えたら、ゲーム中に F9 で読み直せます。",
                "# ---------------------------------------------------------------",
                "",
                "# 例（先頭の # を消すと有効になります）:",
                "# [1001]",
                "# skin = sample_maru",
                "",
            };
            Directory.CreateDirectory(Path.GetDirectoryName(_mappingPath));
            File.WriteAllLines(_mappingPath, lines, new UTF8Encoding(false));
        }

        static void ReadMapping()
        {
            _sections.Clear();
            if (!File.Exists(_mappingPath)) return;
            BattleSection cur = null;
            int no = 0;
            foreach (string raw in File.ReadAllLines(_mappingPath, Encoding.UTF8))
            {
                no++;
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == '#' || line[0] == ';') continue;
                if (line[0] == '[' && line[line.Length - 1] == ']')
                {
                    cur = new BattleSection { Key = line.Substring(1, line.Length - 2).Trim().ToLowerInvariant() };
                    _sections.Add(cur);
                    continue;
                }
                int eq = line.IndexOf('=');
                if (eq <= 0 || cur == null) { Warn("Mapping file line " + no + " ignored: " + line); continue; }
                string key = line.Substring(0, eq).Trim(), val = line.Substring(eq + 1).Trim();
                string lk = key.ToLowerInvariant();
                float f;
                if (lk == "skin") cur.Skin = val;
                else if (lk == "scale") { if (Num(val, out f) && f > 0.01f) cur.Scale = f; }
                else if (lk == "x") { if (Num(val, out f)) cur.X = f; }
                else if (lk == "y") { if (Num(val, out f)) cur.Y = f; }
                else if (lk == "flip") cur.Flip = val.Equals("true", StringComparison.OrdinalIgnoreCase) || val == "1";
                else if (lk.StartsWith("anim.") && key.Length > 5) cur.Anims.Add(new KeyValuePair<string, string>(key.Substring(5).Trim(), val));
                else Warn("Mapping file line " + no + ": unknown setting '" + key + "'");
            }
        }

        static bool Num(string s, out float f)
        {
            return float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out f);
        }

        static BattleSection Find(string key)
        {
            foreach (BattleSection s in _sections) if (s.Key == key && s.Skin.Length > 0) return s;
            return null;
        }

        // ------------------------------------------------------------------ loading a skin

        static SkinSet GetSkin(string name, Material source)
        {
            SkinSet s;
            if (_skins.TryGetValue(name, out s)) return s;
            s = Build(name, source);
            _skins[name] = s;
            if (s.Error != null) Warn("Skin '" + name + "' could not be loaded: " + s.Error);
            else Info("Skin '" + name + "' loaded: Spine " + s.Version + ", " + s.Textures.Count + " page(s), animations: " + string.Join(", ", s.Anims));
            return s;
        }

        static string First(string dir, params string[] patterns)
        {
            foreach (string p in patterns)
            {
                string[] f = Directory.GetFiles(dir, p);
                if (f.Length > 0) { Array.Sort(f, StringComparer.OrdinalIgnoreCase); return f[0]; }
            }
            return null;
        }

        static SkinSet Build(string name, Material source)
        {
            SkinSet s = new SkinSet { Name = name };
            try
            {
                string dir = Path.Combine(_folder, name);
                if (!Directory.Exists(dir)) { s.Error = "フォルダがありません: " + dir; return s; }
                string atlasPath = First(dir, "*.atlas", "*.atlas.txt");
                string skelPath = First(dir, "*.json", "*.skel", "*.skel.bytes");
                if (atlasPath == null) { s.Error = ".atlas ファイルがありません: " + dir; return s; }
                if (skelPath == null) { s.Error = ".json か .skel のファイルがありません: " + dir; return s; }
                if (source == null) { s.Error = "ゲーム側のマテリアルが取れませんでした"; return s; }

                string atlasText = File.ReadAllText(atlasPath, Encoding.UTF8).Replace("\r", "");
                List<string> pages = new List<string>();
                bool pma = false;
                foreach (string raw in atlasText.Split('\n'))
                {
                    string t = raw.Trim();
                    if (t.EndsWith(".png")) pages.Add(t);
                    else if (t.Replace(" ", "").StartsWith("pma:true", StringComparison.OrdinalIgnoreCase)) pma = true;
                }
                if (pages.Count == 0) { s.Error = "atlas にページ（.png で終わる行）がありません。ページ名は小文字の .png で終わる必要があります"; return s; }

                bool straight = false;
                try { straight = source.IsKeywordEnabled("_STRAIGHT_ALPHA_INPUT"); } catch (Exception) { }
                string mode = _cfgPremultiply.Value.Trim().ToLowerInvariant();
                bool premultiply = mode == "yes" || mode == "true" ? true : mode == "no" || mode == "false" ? false : !pma && !straight;

                foreach (string page in pages)
                {
                    string file = Path.Combine(dir, page);
                    if (!File.Exists(file)) { s.Error = "atlas に書かれた画像がありません: " + page; Dispose(s); return s; }
                    Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    tex.hideFlags = HideFlags.HideAndDontSave;
                    s.Textures.Add(tex);
                    if (!ImageConversion.LoadImage(tex, File.ReadAllBytes(file), false)) { s.Error = "PNG を読めませんでした: " + page; Dispose(s); return s; }
                    if (premultiply && tex.format == TextureFormat.RGBA32)
                    {
                        byte[] px = tex.GetRawTextureData();
                        for (int i = 0; i + 3 < px.Length; i += 4)
                        {
                            int a = px[i + 3];
                            if (a == 255) continue;
                            px[i] = (byte)(px[i] * a / 255);
                            px[i + 1] = (byte)(px[i + 1] * a / 255);
                            px[i + 2] = (byte)(px[i + 2] * a / 255);
                        }
                        tex.LoadRawTextureData((Il2CppStructArray<byte>)px);
                    }
                    tex.wrapMode = TextureWrapMode.Clamp;
                    tex.filterMode = FilterMode.Bilinear;
                    tex.Apply(false, true);
                    tex.name = page.Replace(".png", "");
                }

                // The two Spine asset objects refuse to work while their "source text file" slot is empty, and this game
                // cannot create a text asset at run time. The slot is only tested for being filled once the data is in
                // place, so any text asset of the game serves as the filler; its contents are never read.
                TextAsset filler = Filler();
                if (filler == null) { s.Error = "ゲーム側のテキストアセットが見つかりませんでした"; Dispose(s); return s; }

                foreach (Texture2D tex in s.Textures)
                {
                    Material m = new Material(source);
                    m.hideFlags = HideFlags.HideAndDontSave;
                    m.name = tex.name;
                    m.mainTexture = tex;
                    s.Materials.Add(m);
                }
                s.Atlas = ScriptableObject.CreateInstance(Il2CppType.Of<SpineAtlasAsset>()).Cast<SpineAtlasAsset>();
                s.Atlas.hideFlags = HideFlags.HideAndDontSave;
                s.Atlas.name = name + "_Atlas";
                s.Atlas.atlasFile = filler;
                s.Atlas.materials = new Il2CppReferenceArray<Material>(s.Materials.ToArray());
                Spine.Atlas atlas = new Spine.Atlas(new Il2CppSystem.IO.StringReader(atlasText).Cast<Il2CppSystem.IO.TextReader>(), "",
                    new MaterialsTextureLoader(s.Atlas).Cast<Spine.TextureLoader>());
                atlas.FlipV();   // Unity's texture coordinates start at the bottom
                s.Atlas.atlas = atlas;

                s.Asset = ScriptableObject.CreateInstance(Il2CppType.Of<SkeletonDataAsset>()).Cast<SkeletonDataAsset>();
                s.Asset.hideFlags = HideFlags.HideAndDontSave;
                s.Asset.name = name;
                s.Asset.skeletonJSON = filler;
                s.Asset.atlasAssets = new Il2CppReferenceArray<AtlasAssetBase>(new AtlasAssetBase[] { s.Atlas });
                s.Asset.scale = LoadScale;

                bool json = skelPath.EndsWith(".json", StringComparison.OrdinalIgnoreCase);
                Spine.AttachmentLoader loader = new Spine.AtlasAttachmentLoader(new Il2CppReferenceArray<Spine.Atlas>(new Spine.Atlas[] { atlas })).Cast<Spine.AttachmentLoader>();
                Spine.SkeletonData data;
                if (json)
                {
                    string text = File.ReadAllText(skelPath, Encoding.UTF8);
                    Match m = Regex.Match(text, "\"spine\"\\s*:\\s*\"([^\"]*)\"");
                    if (m.Success) s.Version = m.Groups[1].Value;
                    WarnVersion(s);
                    data = SkeletonDataAsset.ReadSkeletonData(text, loader, LoadScale);
                }
                else
                {
                    byte[] bytes = File.ReadAllBytes(skelPath);
                    s.Version = BinaryVersion(bytes);
                    WarnVersion(s);
                    data = SkeletonDataAsset.ReadSkeletonData((Il2CppStructArray<byte>)bytes, loader, LoadScale);
                }
                if (data == null) { s.Error = "スケルトンを読めませんでした"; Dispose(s); return s; }
                s.Data = data;
                s.Asset.InitializeWithData(data);
                try { s.Asset.GetAnimationStateData().DefaultMix = Mathf.Max(0f, _cfgMix.Value); } catch (Exception) { }

                var anims = data.Animations;
                for (int i = 0; i < anims.Count; i++) s.Anims.Add(anims.Items[i].Name);
                if (s.Anims.Count == 0) { s.Error = "アニメーションが 1 つもありません"; Dispose(s); return s; }
                Spine.Skeleton probe = new Spine.Skeleton(data);
                probe.UpdateWorldTransform();
                s.Height = PoseHeight(probe);
                if (s.Height <= 0f) s.Height = data.Height * LoadScale;
                return s;
            }
            catch (Exception e)
            {
                string msg = e.Message;
                if (msg.Length > 300) msg = msg.Substring(0, 300);
                s.Error = msg + (s.Version.Length > 0 && !s.Version.StartsWith("4.1") ? "（データは Spine " + s.Version + " 用です。このゲームは Spine 4.1 です）" : "");
                Dispose(s);
                return s;
            }
        }

        static TextAsset _filler;

        static TextAsset Filler()
        {
            if (_filler != null) return _filler;
            var all = Resources.FindObjectsOfTypeAll(Il2CppType.Of<TextAsset>());
            foreach (UObject o in all)
            {
                if (o == null) continue;
                TextAsset ta = o.TryCast<TextAsset>();
                if (ta != null) { _filler = ta; break; }
            }
            return _filler;
        }

        static void WarnVersion(SkinSet s)
        {
            if (s.Version.Length > 0 && !s.Version.StartsWith("4.1"))
                Warn("Skin '" + s.Name + "' was exported for Spine " + s.Version + "; this game reads Spine 4.1 data. It may fail to load or look wrong.");
        }

        // a Spine 4.x binary file starts with an 8-byte hash, then the version as a short string
        static string BinaryVersion(byte[] b)
        {
            try
            {
                if (b.Length < 12) return "";
                int len = b[8];
                if (len < 2 || len > 20 || 9 + len - 1 > b.Length) return "";
                string v = Encoding.ASCII.GetString(b, 9, len - 1);
                return Regex.IsMatch(v, "^[0-9][0-9A-Za-z.\\-]*$") ? v : "";
            }
            catch (Exception) { return ""; }
        }

        static void Dispose(SkinSet s)
        {
            try
            {
                if (s.Asset != null) UObject.Destroy(s.Asset);
                if (s.Atlas != null) UObject.Destroy(s.Atlas);
                foreach (Material m in s.Materials) if (m != null) UObject.Destroy(m);
                foreach (Texture2D t in s.Textures) if (t != null) UObject.Destroy(t);
            }
            catch (Exception) { }
            s.Asset = null;
            s.Atlas = null;
            s.Data = null;
            s.Materials.Clear();
            s.Textures.Clear();
        }

        // ------------------------------------------------------------------ per actor

        public static void AfterActorUpdate(ActorController __instance)
        {
            if (!_cfgEnabled.Value || Stopped("Actor")) return;
            try
            {
                Rig rig;
                if (!_rigs.TryGetValue(__instance.Pointer, out rig))
                {
                    rig = new Rig { Actor = __instance };
                    _rigs[__instance.Pointer] = rig;
                }
                rig.Calls++;
                if (rig.Test) return;   // driven from Tick
                Step(rig);
            }
            catch (Exception e) { Fail("Actor", e); }
        }

        static void Step(Rig rig)
        {
            if (rig.Done) return;
            if (rig.Go == null)
            {
                if (rig.Sa != null) { rig.Done = true; return; }   // our object went away with the actor
                Attach(rig);
                if (rig.Go == null) return;
            }
            Mirror(rig);
        }

        static void Attach(Rig rig)
        {
            ActorController a = rig.Actor;
            SkeletonAnimation orig = a.characterSpine;
            int id = rig.Id;
            string kind = "test";
            if (!rig.Test)
            {
                ActorInfo info = a.actorInfo;
                if (info == null || orig == null) { if (++rig.Tries > 900) rig.Done = true; return; }
                id = info.id;
                kind = info.type.ToString();
            }
            if (orig == null) { if (++rig.Tries > 900) rig.Done = true; return; }
            if (!orig.valid || orig.skeleton == null) { if (++rig.Tries > 900) rig.Done = true; return; }
            rig.Id = id;
            rig.Orig = orig;

            BattleSection sec = Find(id.ToString(CultureInfo.InvariantCulture));
            if (sec == null && !rig.Test) sec = Find(kind.ToLowerInvariant());
            Spine.SkeletonData od = orig.skeleton.Data;
            SkeletonDataAsset oasset = orig.skeletonDataAsset;
            float oscale = oasset != null ? oasset.scale : LoadScale;
            float oheight = PoseHeight(orig.skeleton);
            if (oheight <= 0f) oheight = od.Height * oscale;
            if (_logged.Add("actor:" + id))
            {
                StringBuilder sb = new StringBuilder();
                var oa = od.Animations;
                for (int i = 0; i < oa.Count; i++) sb.Append(i == 0 ? "" : ", ").Append(oa.Items[i].Name);
                Info("Actor " + id + " (" + kind + ", object '" + a.gameObject.name + "'): height " + oheight.ToString("0.###")
                    + ", animations: " + sb + (sec == null ? "  -> not mapped" : "  -> skin '" + sec.Skin + "'"));
            }
            if (sec == null) { rig.Done = true; return; }

            MeshRenderer origR = orig.GetComponent<MeshRenderer>();
            if (origR == null) { rig.Done = true; return; }
            Material source = null;
            try
            {
                if (oasset != null && oasset.atlasAssets != null && oasset.atlasAssets.Length > 0 && oasset.atlasAssets[0] != null)
                    source = oasset.atlasAssets[0].PrimaryMaterial;
            }
            catch (Exception) { }
            if (source == null) source = origR.sharedMaterial;

            SkinSet skin = GetSkin(sec.Skin, source);
            if (skin.Error != null) { rig.Done = true; return; }

            GameObject go = new GameObject("N2_BattleSkin");
            go.transform.SetParent(orig.transform, false);
            go.layer = orig.gameObject.layer;
            float fit = skin.Height > 0.0001f && oheight > 0.0001f ? oheight / skin.Height : 1f;
            float sc = fit * sec.Scale;
            go.transform.localScale = new Vector3(sec.Flip ? -sc : sc, sc, 1f);
            float unit = oheight > 0.0001f ? oheight : 1f;
            go.transform.localPosition = new Vector3(sec.X * unit, sec.Y * unit, 0f);

            SkeletonAnimation sa = go.AddComponent(Il2CppType.Of<SkeletonAnimation>()).Cast<SkeletonAnimation>();
            sa.skeletonDataAsset = skin.Asset;
            sa.Initialize(true, false);
            MeshRenderer r = go.GetComponent<MeshRenderer>();
            if (!sa.valid || r == null)
            {
                UObject.Destroy(go);
                Warn("Skin '" + sec.Skin + "' could not be shown for actor " + id + ".");
                rig.Done = true;
                return;
            }
            orig.updateWhenInvisible = UpdateMode.FullUpdate;   // the game's skeleton must keep sending its events
            origR.forceRenderingOff = true;

            rig.Go = go;
            rig.Sa = sa;
            rig.R = r;
            rig.OrigR = origR;
            rig.Sec = sec;
            rig.Skin = skin;
            rig.Entry = IntPtr.Zero;
            rig.Anim = "";
            rig.Map.Clear();
        }

        static void Mirror(Rig rig)
        {
            SkeletonAnimation orig = rig.Orig;
            if (orig == null || rig.OrigR == null) { rig.Done = true; return; }
            MeshRenderer or = rig.OrigR, r = rig.R;
            if (!or.forceRenderingOff) or.forceRenderingOff = true;
            if (r.enabled != or.enabled) r.enabled = or.enabled;
            if (r.sortingLayerID != or.sortingLayerID) r.sortingLayerID = or.sortingLayerID;
            if (r.sortingOrder != or.sortingOrder) r.sortingOrder = or.sortingOrder;
            int layer = orig.gameObject.layer;
            if (rig.Go.layer != layer) rig.Go.layer = layer;
            rig.Sa.timeScale = orig.timeScale;

            Spine.Skeleton os = orig.skeleton, ms = rig.Sa.skeleton;
            if (os == null || ms == null) return;
            if (_cfgMirrorColor.Value)
            {
                ms.R = os.R; ms.G = os.G; ms.B = os.B; ms.A = os.A;
            }

            Spine.AnimationState ostate = orig.AnimationState, mstate = rig.Sa.AnimationState;
            if (ostate == null || mstate == null) return;
            mstate.TimeScale = ostate.TimeScale;
            Spine.TrackEntry cur = ostate.GetCurrent(0);
            if (cur == null) return;
            Spine.Animation anim = cur.Animation;
            if (anim == null) return;
            string name = anim.Name;
            float time = cur.TrackTime;
            bool changed = cur.Pointer != rig.Entry || name != rig.Anim || time + 0.0001f < rig.Time;
            rig.Entry = cur.Pointer;
            rig.Anim = name;
            rig.Time = time;
            if (!changed) return;

            bool loop = cur.Loop, fallback;
            string mine = MapAnim(rig, name, out fallback);
            if (mine == null) return;
            Spine.Animation mineAnim = rig.Skin.Data.FindAnimation(mine);
            if (mineAnim == null) return;
            Spine.TrackEntry e = mstate.SetAnimation(0, mineAnim, loop || fallback);
            if (e != null && !loop && !fallback && _cfgMatchLength.Value)
            {
                float theirs = cur.AnimationEnd - cur.AnimationStart, ours = mineAnim.Duration;
                if (theirs > 0.05f && ours > 0.05f) e.TimeScale = Mathf.Clamp(ours / theirs, 0.2f, 5f);
            }
        }

        // Height of what the skeleton shows in its present pose, in its own units (0 = cannot tell).
        // The size written in a Spine file is no good for this: it also counts parts that only show during a move.
        static float PoseHeight(Spine.Skeleton sk)
        {
            try
            {
                float x, y, w, h;
                Il2CppStructArray<float> buffer = new Il2CppStructArray<float>(8);
                sk.GetBounds(out x, out y, out w, out h, ref buffer);
                return h > 0.0001f && h < 1e6f ? h : 0f;
            }
            catch (Exception) { return 0f; }
        }

        static readonly string[] IdleNames = { "idle", "stand", "default", "wait" };
        static readonly string[] ReadyNames = { "ready", "prepare" };
        static readonly string[] DamagedNames = { "damaged", "damage", "hurt", "hit" };
        static readonly string[] DieNames = { "die", "dead", "death" };
        static readonly string[] GuardNames = { "guard", "defend", "defense", "block" };
        static readonly string[] SkillNames = { "skill", "attack", "atk", "cast" };

        // which of our animations stands for the game's animation; fallback = nothing fitting, so the idle one is looped
        static string MapAnim(Rig rig, string game, out bool fallback)
        {
            fallback = false;
            string hit;
            if (rig.Map.TryGetValue(game, out hit))
            {
                if (hit.Length > 0 && hit[0] == '~') { fallback = true; return hit.Substring(1); }
                return hit;
            }
            List<string> have = rig.Skin.Anims;
            hit = null;
            foreach (var kv in rig.Sec.Anims)   // 1. the mapping file, exact name
                if (kv.Key.Equals(game, StringComparison.OrdinalIgnoreCase)) { hit = Exact(have, kv.Value); if (hit != null) break; }
            if (hit == null)
                foreach (var kv in rig.Sec.Anims)   // 2. the mapping file, "Skill*"
                    if (kv.Key.EndsWith("*") && game.StartsWith(kv.Key.Substring(0, kv.Key.Length - 1), StringComparison.OrdinalIgnoreCase))
                    { hit = Exact(have, kv.Value); if (hit != null) break; }
            if (hit == null) hit = Exact(have, game);   // 3. the same name
            if (hit == null)   // 4. usual names
            {
                string g = game.ToLowerInvariant();
                string[] names = g.StartsWith("skill") ? SkillNames : g == "idle" ? IdleNames : g == "ready" ? ReadyNames
                    : g == "damaged" ? DamagedNames : g == "die" ? DieNames : g == "guard" ? GuardNames : null;
                if (names != null) hit = Like(have, names);
            }
            if (hit == null)
            {
                hit = Like(have, IdleNames) ?? have[0];
                fallback = true;
                if (_logged.Add("anim:" + rig.Skin.Name + ":" + game))
                    Info("Skin '" + rig.Skin.Name + "' has no animation for '" + game + "'; '" + hit + "' is shown meanwhile. "
                        + "Add a line  anim." + game + " = <name>  to the mapping file to choose one.");
            }
            rig.Map[game] = (fallback ? "~" : "") + hit;
            return hit;
        }

        static string Exact(List<string> have, string name)
        {
            foreach (string h in have) if (h.Equals(name, StringComparison.OrdinalIgnoreCase)) return h;
            return null;
        }

        static string Like(List<string> have, string[] names)
        {
            foreach (string n in names)
                foreach (string h in have) if (h.Equals(n, StringComparison.OrdinalIgnoreCase)) return h;
            foreach (string n in names)
                foreach (string h in have) if (h.ToLowerInvariant().Contains(n)) return h;
            return null;
        }

        static void Detach(Rig rig)
        {
            try
            {
                if (rig.Go != null) UObject.Destroy(rig.Go);
                if (rig.OrigR != null) rig.OrigR.forceRenderingOff = false;
            }
            catch (Exception) { }
            rig.Go = null;
            rig.Sa = null;
            rig.Done = false;
            rig.Tries = 0;
        }

        static void DetachAll()
        {
            foreach (Rig rig in _rigs.Values) Detach(rig);
            if (_test.Count == 0) _rigs.Clear();
            foreach (SkinSet s in _skins.Values) Dispose(s);
            _skins.Clear();
            _logged.Clear();
        }

        // ------------------------------------------------------------------ once per frame

        public static void Tick()
        {
            if (Stopped("Tick")) return;
            try
            {
                _ticks++;
                if (_reloadKey != KeyCode.None && Input.GetKeyDown(_reloadKey)) Reload();
                if ((_ticks % 600) == 0) Sweep();
                if (!_checked && _ticks > 120) { _checked = true; CheckSkins(); }
                if (_cfgTest.Value.Trim().Length > 0) TestTick();
            }
            catch (Exception e) { Fail("Tick", e); }
        }

        static void Reload()
        {
            DetachAll();
            ReadMapping();
            int n = 0;
            foreach (BattleSection s in _sections) if (s.Skin.Length > 0) n++;
            Info("Reloaded: " + n + " mapped entries.");
            CheckSkins();
            if (_cfgShowMessages.Value)
            {
                try { ViewManager vm = ViewManager.Instance; if (vm != null) vm.Tips("戦闘スキンの割り当てを読み直しました（" + n + " 件）"); }
                catch (Exception) { }
            }
        }

        static void Sweep()
        {
            List<IntPtr> dead = null;
            foreach (var kv in _rigs)
                if (kv.Value.Actor == null) { if (dead == null) dead = new List<IntPtr>(); dead.Add(kv.Key); }
            if (dead != null) foreach (IntPtr p in dead) _rigs.Remove(p);
        }

        // Tries every mapped skin once so that a broken file is reported before a battle starts.
        static void CheckSkins()
        {
            Shader sh = Shader.Find("Spine/Skeleton");
            if (sh == null) { Info("Skins are checked when a battle starts (no Spine shader loaded yet)."); return; }
            Material m = new Material(sh);
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (BattleSection sec in _sections)
            {
                if (sec.Skin.Length == 0 || !seen.Add(sec.Skin)) continue;
                SkinSet s = Build(sec.Skin, m);
                if (s.Error != null) Warn("Check: skin '" + sec.Skin + "' ([" + sec.Key + "]) cannot be loaded: " + s.Error);
                else Info("Check: skin '" + sec.Skin + "' ([" + sec.Key + "]) is fine: Spine " + s.Version + ", animations: " + string.Join(", ", s.Anims));
                Dispose(s);
            }
            UObject.Destroy(m);
        }

        // ------------------------------------------------------------------ test without a battle (Battle.TestActors)

        static readonly List<Rig> _test = new List<Rig>();
        static readonly List<Rig> _plain = new List<Rig>();
        static float _testStart = -1f;
        static int _testStep;
        static readonly Vector3 TestOrigin = new Vector3(3000f, 3000f, 0f);
        const float TestGap = 7f;

        static void TestTick()
        {
            if (_testStep < 0 || _ticks < 300) return;
            if (_testStep == 0)
            {
                _testStep = 1;
                _testStart = Time.realtimeSinceStartup;
                int n = 0;
                foreach (string part in _cfgTest.Value.Split(','))
                {
                    int id;
                    if (!int.TryParse(part.Trim(), out id)) continue;
                    for (int k = 0; k < 2; k++)   // left: with the skin, right: the game's own, for comparison
                    {
                        GameObject prefab = PrefabUtils.LoadCharacter(id);
                        if (prefab == null) { Warn("Test: no character prefab for " + id); break; }
                        GameObject go = UObject.Instantiate(prefab);
                        go.name = "N2_Test_" + id + (k == 0 ? "" : "_plain");
                        go.transform.position = TestOrigin + new Vector3(n * TestGap, 0f, 0f);
                        n++;
                        // the game does the same when a battle starts: the prefab gets its controller added
                        ActorController ac = go.AddComponent(Il2CppType.Of<ActorController>()).Cast<ActorController>();
                        Rig rig = new Rig { Actor = ac, Test = true, Id = id, Done = k == 1 };
                        _rigs[ac.Pointer] = rig;
                        (k == 0 ? _test : _plain).Add(rig);
                    }
                }
                Info("Test: created " + n + " character object(s).");
                if (n == 0) _testStep = -1;
                return;
            }
            foreach (Rig rig in _test) { try { Step(rig); } catch (Exception e) { Warn("Test step: " + e.Message); rig.Done = true; } }
            float t = Time.realtimeSinceStartup - _testStart;
            if (_testStep == 1 && t > 1.6f) { Shot("1-idle"); Play("Skill"); _testStep = 2; }
            else if (_testStep == 2 && t > 2.0f) { Shot("2-skill"); _testStep = 3; }
            else if (_testStep == 3 && t > 3.6f) { Play("Damaged"); _testStep = 4; }
            else if (_testStep == 4 && t > 3.8f) { Shot("3-damaged"); Play("Die"); _testStep = 5; }
            else if (_testStep == 5 && t > 5.2f)
            {
                Shot("4-die");
                foreach (Rig rig in _test) Info("Test: actor " + rig.Id + ": the game called its Update " + rig.Calls + " time(s) while the test ran.");
                if (_test.Count > 0) BinaryCheck(_test[0]);
                foreach (Rig rig in _test) if (rig.Actor != null) UObject.Destroy(rig.Actor.gameObject);
                foreach (Rig rig in _plain) if (rig.Actor != null) UObject.Destroy(rig.Actor.gameObject);
                _test.Clear();
                _plain.Clear();
                _testStep = -1;
                Info("Test: done. Pictures are in " + Paths.BepInExRootPath + " (portraits-battle-test-*.png).");
            }
        }

        // Reads the game's own skeleton file through the same call a .skel file of a skin goes through.
        static void BinaryCheck(Rig rig)
        {
            try
            {
                SkeletonDataAsset oasset = rig.Actor.characterSpine.skeletonDataAsset;
                TextAsset file = oasset.skeletonJSON;
                bool binary = file.name.ToLowerInvariant().Contains(".skel");
                if (!binary) { Info("Test: the game's skeleton file '" + file.name + "' is not binary; the .skel reader was not tried."); return; }
                byte[] bytes = file.bytes;
                Spine.AttachmentLoader loader = new Spine.AtlasAttachmentLoader(oasset.GetAtlasArray()).Cast<Spine.AttachmentLoader>();
                Spine.SkeletonData d = SkeletonDataAsset.ReadSkeletonData((Il2CppStructArray<byte>)bytes, loader, oasset.scale);
                Info("Test: .skel reader is fine (" + bytes.Length + " bytes, version " + BinaryVersion(bytes) + ", " + d.Animations.Count + " animations).");
            }
            catch (Exception e) { Warn("Test: .skel reader failed: " + e.Message); }
        }

        // plays the game's animation whose name starts with the given word on every test character
        static void Play(string prefix)
        {
            List<Rig> all = new List<Rig>(_test);
            all.AddRange(_plain);
            foreach (Rig rig in all)
            {
                try
                {
                    SkeletonAnimation orig = rig.Actor.characterSpine;
                    if (orig == null || orig.skeleton == null) continue;
                    var oa = orig.skeleton.Data.Animations;
                    string found = null;
                    for (int i = 0; i < oa.Count && found == null; i++)
                        if (oa.Items[i].Name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) found = oa.Items[i].Name;
                    if (found == null) { Info("Test: actor " + rig.Id + " has no '" + prefix + "' animation"); continue; }
                    orig.AnimationState.SetAnimation(0, found, false);
                }
                catch (Exception e) { Warn("Test play: " + e.Message); }
            }
        }

        static void Shot(string tag)
        {
            GameObject camGo = null;
            RenderTexture rt = null;
            RenderTexture prev = RenderTexture.active;
            try
            {
                int count = _test.Count + _plain.Count;
                camGo = new GameObject("N2_TestCam");
                Camera cam = camGo.AddComponent(Il2CppType.Of<Camera>()).Cast<Camera>();
                cam.enabled = false;
                cam.orthographic = true;
                float width = Mathf.Max(16f, count * TestGap + 2f);
                cam.orthographicSize = width * 9f / 16f / 2f;
                cam.transform.position = TestOrigin + new Vector3((count - 1) * TestGap / 2f, cam.orthographicSize - 1.5f, -20f);
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.35f, 0.38f, 0.42f, 1f);
                cam.cullingMask = -1;
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 100f;
                rt = RenderTexture.GetTemporary(1280, 720, 24, RenderTextureFormat.ARGB32);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                Texture2D tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                tex.Apply();
                string file = Path.Combine(Paths.BepInExRootPath, "portraits-battle-test-" + tag + ".png");
                File.WriteAllBytes(file, ImageConversion.EncodeToPNG(tex));
                UObject.Destroy(tex);
                cam.targetTexture = null;
                Info("Test: saved " + file);
            }
            catch (Exception e) { Warn("Test picture '" + tag + "': " + e.Message); }
            finally
            {
                RenderTexture.active = prev;
                if (rt != null) RenderTexture.ReleaseTemporary(rt);
                if (camGo != null) UObject.Destroy(camGo);
            }
        }

        // ------------------------------------------------------------------ errors

        static bool Stopped(string what)
        {
            int n;
            return _fails.TryGetValue(what, out n) && n >= 3;
        }

        static void Fail(string what, Exception e)
        {
            int n;
            _fails.TryGetValue(what, out n);
            _fails[what] = ++n;
            string msg = e.ToString();
            if (msg.Length > 600) msg = msg.Substring(0, 600);
            Warn(what + " failed (" + n + "/3)" + (n >= 3 ? ", this part is now off" : "") + ": " + msg);
        }
    }
}
