#if UNITY_EDITOR
using System.Linq;
using HunterVsDino.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace HunterVsDino.EditorTools
{
    /// <summary>
    /// Builds the game shell (options prefab, Menu scene, pause panel, result buttons) in palette style.
    /// Re-runnable: Tools > Hunter vs Dino > Rebuild Shell. Kept as code so the UI can be regenerated
    /// after style changes instead of hand-editing dozens of RectTransforms.
    /// </summary>
    public static class ShellBuilder
    {
        private const string OptionsPrefabPath = "Assets/_Game/Prefabs/UI/OptionsPanel.prefab";
        private const string AudioPrefabPath = "Assets/_Game/Prefabs/Systems/AudioManager.prefab";
        private const string GroundPrefabPath = "Assets/_Game/Prefabs/Systems/JungleGround.prefab";
        private const string VolumePrefabPath = "Assets/_Game/Prefabs/Systems/GlobalVolume.prefab";
        private const string MenuScenePath = "Assets/_Game/Scenes/Menu.unity";
        private const string GameScenePath = "Assets/_Game/Scenes/Game.unity";

        private static TMPro.TMP_FontAsset Font => TMPro.TMP_Settings.defaultFontAsset;

        // ------------------------------------------------------------------ entry points
        [MenuItem("Tools/Hunter vs Dino/Rebuild Shell")]
        public static string BuildAll()
        {
            var log = new System.Text.StringBuilder();
            EnsureFolder("Assets/_Game/Prefabs", "UI");
            EnsureFolder("Assets/_Game/Prefabs", "Systems");
            log.AppendLine(BuildSystemPrefabs());
            log.AppendLine(BuildOptionsPrefab());
            log.AppendLine(BuildMenuScene());
            log.AppendLine(BuildGameSceneShell());
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MenuScenePath, true),
                new EditorBuildSettingsScene(GameScenePath, true)
            };
            log.AppendLine("build scenes: Menu, Game");
            return log.ToString();
        }

        // ------------------------------------------------------------------ prefabs shared by both scenes
        private static string BuildSystemPrefabs()
        {
            var scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
            GameObject Root(string n) => scene.GetRootGameObjects().First(g => g.name == n);
            PrefabUtility.SaveAsPrefabAssetAndConnect(Root("AudioManager"), AudioPrefabPath, InteractionMode.AutomatedAction);
            PrefabUtility.SaveAsPrefabAssetAndConnect(Root("Ground"), GroundPrefabPath, InteractionMode.AutomatedAction);
            PrefabUtility.SaveAsPrefabAssetAndConnect(Root("Global Volume"), VolumePrefabPath, InteractionMode.AutomatedAction);
            EditorSceneManager.SaveScene(scene);
            return "system prefabs: AudioManager, JungleGround, GlobalVolume";
        }

        // ------------------------------------------------------------------ options
        private static string BuildOptionsPrefab()
        {
            var host = new GameObject("OptionsPanel", typeof(RectTransform));
            var hostRt = (RectTransform)host.transform; Stretch(hostRt);
            var root = Panel("Root", hostRt, Palette.Shadow.WithAlpha(0.85f), raycast: true);
            Stretch(root);

            var box = Panel("Box", root, Palette.Shadow.WithAlpha(0.95f), raycast: true);
            Center(box, new Vector2(0, 0), new Vector2(900, 760));
            box.gameObject.AddComponent<Outline>().effectColor = Palette.CharacterSecondary.WithAlpha(0.6f);

            Text("Title", box, "OPÇÕES", 64, Palette.Gold, new Vector2(0, 310), new Vector2(800, 90), bold: true);

            float y = 200;
            Slider Row(string label)
            {
                Text(label + "Label", box, label, 32, Palette.Text, new Vector2(-220, y), new Vector2(360, 50), align: TMPro.TextAlignmentOptions.Left);
                var s = MakeSlider(box, new Vector2(170, y));
                y -= 75;
                return s;
            }
            Toggle ToggleRow(string label)
            {
                Text(label + "Label", box, label, 32, Palette.Text, new Vector2(-220, y), new Vector2(360, 50), align: TMPro.TextAlignmentOptions.Left);
                var t = MakeToggle(box, new Vector2(170, y));
                y -= 70;
                return t;
            }
            var master = Row("Volume geral");
            var music = Row("Música");
            var sfx = Row("Efeitos");
            var full = ToggleRow("Tela cheia");
            Text("ResolutionLabel", box, "Resolução", 32, Palette.Text, new Vector2(-220, y), new Vector2(360, 50), align: TMPro.TextAlignmentOptions.Left);
            var dropdown = MakeDropdown(box, new Vector2(170, y));
            y -= 75;
            var shake = ToggleRow("Tremor de tela");
            var numbers = ToggleRow("Números de dano");
            var back = MakeButton("Back", box, "Voltar", new Vector2(0, -320), new Vector2(320, 76));

            var panel = host.AddComponent<UI.OptionsPanel>();
            var so = new SerializedObject(panel);
            so.FindProperty("root").objectReferenceValue = root.gameObject;
            so.FindProperty("master").objectReferenceValue = master;
            so.FindProperty("music").objectReferenceValue = music;
            so.FindProperty("sfx").objectReferenceValue = sfx;
            so.FindProperty("fullscreen").objectReferenceValue = full;
            so.FindProperty("screenShake").objectReferenceValue = shake;
            so.FindProperty("damageNumbers").objectReferenceValue = numbers;
            so.FindProperty("resolution").objectReferenceValue = dropdown;
            so.FindProperty("back").objectReferenceValue = back;
            so.ApplyModifiedPropertiesWithoutUndo();
            root.gameObject.SetActive(false);

            PrefabUtility.SaveAsPrefabAsset(host, OptionsPrefabPath);
            Object.DestroyImmediate(host);
            return "options prefab: " + OptionsPrefabPath;
        }

        // ------------------------------------------------------------------ menu scene
        private static string BuildMenuScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true; cam.orthographicSize = 7f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Palette.Ground;
            camGo.transform.position = new Vector3(0, 0, -10);
            camGo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing = true;
            camGo.AddComponent<AudioListener>();

            var light = new GameObject("Global Light 2D").AddComponent<UnityEngine.Rendering.Universal.Light2D>();
            light.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Global;

            PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(GroundPrefabPath));
            PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(VolumePrefabPath));
            PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(AudioPrefabPath));

            // Live backdrop: wandering dinos, slow camera pan.
            var backdrop = new GameObject("Backdrop").AddComponent<FX.MenuBackdrop>();
            var bso = new SerializedObject(backdrop);
            bso.FindProperty("cameraTransform").objectReferenceValue = camGo.transform;
            bso.FindProperty("defaultPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Enemies.EnemyController>("Assets/_Game/Prefabs/Enemies/Enemy.prefab");
            var species = bso.FindProperty("species");
            var ids = new[] { "Raptor", "Raptor", "Compsognathus", "Triceratops", "Anquilossauro", "Pterodactilo", "Raptor" };
            species.arraySize = ids.Length;
            for (int i = 0; i < ids.Length; i++)
                species.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<Enemies.EnemyData>($"Assets/_Game/Data/Enemies/{ids[i]}.asset");
            bso.ApplyModifiedPropertiesWithoutUndo();

            var es = new GameObject("EventSystem");
            es.AddComponent<UnityEngine.EventSystems.EventSystem>();
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();

            var canvas = MakeCanvas("UI");
            var menuRoot = new GameObject("MainMenu", typeof(RectTransform)).GetComponent<RectTransform>();
            menuRoot.SetParent(canvas, false); Stretch(menuRoot);
            var root = new GameObject("Root", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(menuRoot, false); Stretch(root);
            // Scrim behind the text so it reads over the moving jungle.
            var scrim = Panel("Scrim", root, Palette.Shadow.WithAlpha(0.55f), raycast: false);
            scrim.anchorMin = new Vector2(0.5f, 0f); scrim.anchorMax = new Vector2(0.5f, 1f);
            scrim.sizeDelta = new Vector2(980, 0); scrim.anchoredPosition = Vector2.zero;

            var title = new GameObject("Title", typeof(RectTransform)).GetComponent<RectTransform>();
            title.SetParent(root, false);
            title.anchorMin = title.anchorMax = new Vector2(0.5f, 0.68f);
            title.sizeDelta = new Vector2(1400, 260);
            Text("Shadow", title, "HUNTER <size=70%>vs</size> DINO", 150, Palette.Shadow, new Vector2(8, -8), new Vector2(1400, 220), bold: true);
            Text("Name", title, "HUNTER <size=70%>vs</size> DINO", 150, Palette.Gold, Vector2.zero, new Vector2(1400, 220), bold: true);
            Text("Tagline", title, "SOBREVIVA 15 MINUTOS  ·  DOME A HORDA  ·  DERRUBE O T-REX", 26, Palette.Text.WithAlpha(0.75f), new Vector2(0, -130), new Vector2(1400, 40));

            var play = MakeButton("Play", root, "Jogar", new Vector2(0, -60), new Vector2(420, 84), anchorY: 0.5f);
            var shop = MakeButton("Shop", root, "Loja de DNA", new Vector2(0, -160), new Vector2(420, 72), anchorY: 0.5f);
            var options = MakeButton("Options", root, "Opções", new Vector2(0, -250), new Vector2(420, 72), anchorY: 0.5f);
            var quit = MakeButton("Quit", root, "Sair", new Vector2(0, -340), new Vector2(420, 72), anchorY: 0.5f);

            var dna = Text("DNA", root, "DNA 0", 40, Palette.DNA, Vector2.zero, new Vector2(400, 60), bold: true, align: TMPro.TextAlignmentOptions.Right);
            var dnaRt = (RectTransform)dna.transform; dnaRt.anchorMin = dnaRt.anchorMax = dnaRt.pivot = new Vector2(1, 1); dnaRt.anchoredPosition = new Vector2(-40, -30);
            var rec = Text("Record", root, "", 24, Palette.Text.WithAlpha(0.7f), Vector2.zero, new Vector2(1400, 40));
            var recRt = (RectTransform)rec.transform; recRt.anchorMin = recRt.anchorMax = new Vector2(0.5f, 0.06f);

            var opt = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(OptionsPrefabPath), canvas);

            var mm = menuRoot.gameObject.AddComponent<UI.MainMenu>();
            var mso = new SerializedObject(mm);
            mso.FindProperty("root").objectReferenceValue = root.gameObject;
            mso.FindProperty("title").objectReferenceValue = title;
            mso.FindProperty("dnaLabel").objectReferenceValue = dna;
            mso.FindProperty("recordLabel").objectReferenceValue = rec;
            mso.FindProperty("play").objectReferenceValue = play;
            mso.FindProperty("shop").objectReferenceValue = shop;
            mso.FindProperty("options").objectReferenceValue = options;
            mso.FindProperty("quit").objectReferenceValue = quit;
            mso.FindProperty("optionsPanel").objectReferenceValue = opt.GetComponent<UI.OptionsPanel>();
            mso.FindProperty("shopPanel").objectReferenceValue = BuildShop(canvas, mm);
            mso.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, MenuScenePath);
            return "menu scene: " + MenuScenePath;
        }

        private const string MetaShopPath = "Assets/_Game/Data/Meta/MetaShop.asset";

        private static GameObject BuildShop(RectTransform canvas, UI.MainMenu menu)
        {
            var shopAsset = AssetDatabase.LoadAssetAtPath<Progression.MetaShop>(MetaShopPath);
            var host = Panel("ShopPanel", canvas, Palette.Shadow.WithAlpha(0.9f), raycast: true); Stretch(host);
            Text("Title", host, "LOJA DE DNA", 80, Palette.DNA, new Vector2(0, 415), new Vector2(1400, 110), bold: true);
            Text("Subtitle", host, "Melhorias permanentes para todas as próximas expedições", 28, Palette.Text.WithAlpha(0.75f), new Vector2(0, 360), new Vector2(1400, 44));
            var dna = Text("DNA", host, "DNA 0", 44, Palette.DNA, new Vector2(0, 300), new Vector2(600, 60), bold: true);

            int count = shopAsset != null ? shopAsset.upgrades.Count : 7;
            var cards = new UI.ShopCard[count];
            const int perRow = 4;
            Vector2 size = new(400, 250);
            for (int i = 0; i < count; i++)
            {
                int row = i / perRow, col = i % perRow;
                int inRow = Mathf.Min(perRow, count - row * perRow);
                float x = (col - (inRow - 1) * 0.5f) * (size.x + 30);
                float y = 115 - row * (size.y + 30);
                var card = Panel("Card" + (i + 1), host, Palette.Ground, raycast: false);
                Center(card, new Vector2(x, y), size);
                card.gameObject.AddComponent<Outline>().effectColor = Palette.CharacterSecondary.WithAlpha(0.5f);
                var accent = Panel("Accent", card, Palette.DNA, raycast: false);
                accent.anchorMin = new Vector2(0, 1); accent.anchorMax = new Vector2(1, 1); accent.pivot = new Vector2(0.5f, 1);
                accent.sizeDelta = new Vector2(0, 10); accent.anchoredPosition = Vector2.zero;
                var title = Text("Title", card, "Upgrade", 32, Palette.Text, new Vector2(0, 85), new Vector2(370, 44), bold: true);
                var tiers = Text("Tiers", card, "• • •", 64, Palette.Text, new Vector2(0, 42), new Vector2(370, 50));
                var desc = Text("Description", card, "", 24, Palette.Text.WithAlpha(0.85f), new Vector2(0, -15), new Vector2(370, 70));
                var buy = MakeButton("Buy", card, "0 DNA", new Vector2(0, -88), new Vector2(240, 56));
                var sc = card.gameObject.AddComponent<UI.ShopCard>();
                var so = new SerializedObject(sc);
                so.FindProperty("accent").objectReferenceValue = accent.GetComponent<Image>();
                so.FindProperty("title").objectReferenceValue = title;
                so.FindProperty("description").objectReferenceValue = desc;
                so.FindProperty("tiers").objectReferenceValue = tiers;
                so.FindProperty("buyButton").objectReferenceValue = buy;
                so.FindProperty("buyLabel").objectReferenceValue = buy.GetComponentInChildren<TMPro.TMP_Text>();
                so.ApplyModifiedPropertiesWithoutUndo();
                cards[i] = sc;
            }
            var back = MakeButton("Back", host, "Voltar", new Vector2(0, -405), new Vector2(320, 68));

            var panel = host.gameObject.AddComponent<UI.ShopPanel>();
            var pso = new SerializedObject(panel);
            pso.FindProperty("shop").objectReferenceValue = shopAsset;
            pso.FindProperty("mainMenu").objectReferenceValue = menu;
            pso.FindProperty("dnaLabel").objectReferenceValue = dna;
            var arr = pso.FindProperty("cards"); arr.arraySize = cards.Length;
            for (int i = 0; i < cards.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = cards[i];
            pso.FindProperty("back").objectReferenceValue = back;
            pso.ApplyModifiedPropertiesWithoutUndo();
            host.gameObject.SetActive(false);
            return host.gameObject;
        }

        // ------------------------------------------------------------------ game scene: pause + result buttons
        private static string BuildGameSceneShell()
        {
            var scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
            var ui = scene.GetRootGameObjects().First(g => g.name == "UI").transform;
            var run = scene.GetRootGameObjects().First(g => g.name == "Run");
            var gm = run.GetComponent<GameManager>();

            foreach (var n in new[] { "PauseMenu", "OptionsPanel" }) { var o = ui.Find(n); if (o) Object.DestroyImmediate(o.gameObject); }

            var opt = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(OptionsPrefabPath), ui);
            opt.name = "OptionsPanel";

            var host = new GameObject("PauseMenu", typeof(RectTransform)).GetComponent<RectTransform>();
            host.SetParent(ui, false); Stretch(host);
            host.SetSiblingIndex(opt.transform.GetSiblingIndex()); // under options, over HUD
            var root = Panel("Root", host, Palette.Shadow.WithAlpha(0.75f), raycast: true); Stretch(root);
            Text("Title", root, "PAUSADO", 90, Palette.Gold, new Vector2(0, 230), new Vector2(900, 120), bold: true);
            var resume = MakeButton("Resume", root, "Continuar", new Vector2(0, 80), new Vector2(420, 80));
            var options = MakeButton("Options", root, "Opções", new Vector2(0, -15), new Vector2(420, 72));
            var restart = MakeButton("Restart", root, "Recomeçar", new Vector2(0, -105), new Vector2(420, 72));
            var menu = MakeButton("Menu", root, "Menu principal", new Vector2(0, -195), new Vector2(420, 72));
            Text("Hint", root, "Esc / P / Start para continuar", 24, Palette.Text.WithAlpha(0.6f), new Vector2(0, -290), new Vector2(900, 40));
            var pm = host.gameObject.AddComponent<UI.PauseMenu>();
            var pso = new SerializedObject(pm);
            pso.FindProperty("gameManager").objectReferenceValue = gm;
            pso.FindProperty("root").objectReferenceValue = root.gameObject;
            pso.FindProperty("resume").objectReferenceValue = resume;
            pso.FindProperty("options").objectReferenceValue = options;
            pso.FindProperty("restart").objectReferenceValue = restart;
            pso.FindProperty("menu").objectReferenceValue = menu;
            pso.FindProperty("optionsPanel").objectReferenceValue = opt.GetComponent<UI.OptionsPanel>();
            pso.ApplyModifiedPropertiesWithoutUndo();
            root.gameObject.SetActive(false);

            // Result screen: "Jogar de novo" + "Menu" side by side, restyled with the palette.
            var goRoot = ui.Find("GameOverPanel/Root");
            var oldMenu = goRoot.Find("MenuButton"); if (oldMenu) Object.DestroyImmediate(oldMenu.gameObject);
            var restartBtn = goRoot.Find("RestartButton");
            ((RectTransform)restartBtn).anchoredPosition = new Vector2(-220, -130);
            StyleButton(restartBtn.GetComponent<Button>());
            var menuBtn = MakeButton("MenuButton", goRoot, "Menu", new Vector2(220, -130), ((RectTransform)restartBtn).sizeDelta);
            var hint = goRoot.Find("Hint"); if (hint) hint.GetComponent<TMPro.TMP_Text>().text = "R / Start: jogar de novo";
            var gop = ui.Find("GameOverPanel").GetComponent<UI.GameOverPanel>();
            var gso = new SerializedObject(gop);
            gso.FindProperty("menuButton").objectReferenceValue = menuBtn;
            gso.ApplyModifiedPropertiesWithoutUndo();

            // DNA shop effects in the run + the level-up "reroll" button.
            var meta = run.GetComponent<Progression.MetaProgression>();
            if (meta == null) meta = run.AddComponent<Progression.MetaProgression>();
            var meso = new SerializedObject(meta);
            meso.FindProperty("shop").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Progression.MetaShop>(MetaShopPath);
            meso.ApplyModifiedPropertiesWithoutUndo();

            var luRoot = ui.Find("LevelUpPanel/Root");
            var oldR = luRoot.Find("Reroll"); if (oldR) Object.DestroyImmediate(oldR.gameObject);
            var reroll = MakeButton("Reroll", luRoot, "Trocar cartas", new Vector2(0, -290), new Vector2(460, 64));
            var lso = new SerializedObject(ui.Find("LevelUpPanel").GetComponent<UI.LevelUpPanel>());
            lso.FindProperty("meta").objectReferenceValue = meta;
            lso.FindProperty("rerollButton").objectReferenceValue = reroll;
            lso.FindProperty("rerollLabel").objectReferenceValue = reroll.GetComponentInChildren<TMPro.TMP_Text>();
            lso.ApplyModifiedPropertiesWithoutUndo();

            // The AudioManager in this scene becomes an instance of the shared prefab (already connected above).
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return "game scene: pause menu, options, result buttons";
        }

        // ------------------------------------------------------------------ UI kit (palette style)
        private static RectTransform MakeCanvas(string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var c = go.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay;
            var s = go.AddComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920, 1080); s.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return (RectTransform)go.transform;
        }

        private static RectTransform Panel(string name, Transform parent, Color color, bool raycast)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            var img = rt.gameObject.AddComponent<Image>(); img.color = color; img.raycastTarget = raycast;
            return rt;
        }

        private static TMPro.TextMeshProUGUI Text(string name, Transform parent, string text, float size, Color color,
            Vector2 pos, Vector2 box, bool bold = false, TMPro.TextAlignmentOptions align = TMPro.TextAlignmentOptions.Center)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchoredPosition = pos; rt.sizeDelta = box;
            var t = rt.gameObject.AddComponent<TMPro.TextMeshProUGUI>();
            t.font = Font; t.text = text; t.fontSize = size; t.color = color; t.alignment = align;
            t.raycastTarget = false; t.richText = true;
            if (bold) t.fontStyle = TMPro.FontStyles.Bold;
            return t;
        }

        private static void StyleButton(Button b)
        {
            var c = b.colors;
            c.normalColor = Palette.CharacterSecondary;
            c.highlightedColor = Palette.Gold; c.selectedColor = Palette.Gold;
            c.pressedColor = Palette.Threat; c.disabledColor = Palette.CharacterSecondary.WithAlpha(0.35f);
            c.colorMultiplier = 1f; c.fadeDuration = 0.08f;
            b.colors = c;
            if (b.targetGraphic is Image img) img.color = Color.white;
            var label = b.GetComponentInChildren<TMPro.TMP_Text>();
            if (label != null) { label.color = Palette.Shadow; label.fontStyle = TMPro.FontStyles.Bold; }
        }

        private static Button MakeButton(string name, Transform parent, string label, Vector2 pos, Vector2 size, float anchorY = 0.5f)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, anchorY);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            var img = rt.gameObject.AddComponent<Image>();
            var b = rt.gameObject.AddComponent<Button>(); b.targetGraphic = img;
            rt.gameObject.AddComponent<Outline>().effectColor = Palette.Shadow;
            Text("Label", rt, label, 36, Palette.Shadow, Vector2.zero, size, bold: true);
            StyleButton(b);
            return b;
        }

        private static Slider MakeSlider(Transform parent, Vector2 pos)
        {
            var go = DefaultControls.CreateSlider(new DefaultControls.Resources());
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform; rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(380, 26);
            var s = go.GetComponent<Slider>();
            s.minValue = 0f; s.maxValue = 1f;
            go.transform.Find("Background").GetComponent<Image>().color = Palette.GroundDetail;
            go.transform.Find("Fill Area/Fill").GetComponent<Image>().color = Palette.AccentXP;
            var handle = go.transform.Find("Handle Slide Area/Handle");
            handle.GetComponent<Image>().color = Palette.Text;
            ((RectTransform)handle).sizeDelta = new Vector2(26, 0);
            var c = s.colors; c.highlightedColor = Palette.Gold; c.selectedColor = Palette.Gold; s.colors = c;
            return s;
        }

        private static Toggle MakeToggle(Transform parent, Vector2 pos)
        {
            var go = DefaultControls.CreateToggle(new DefaultControls.Resources());
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform; rt.anchoredPosition = pos + new Vector2(-150, 0); rt.sizeDelta = new Vector2(60, 50);
            var bg = go.transform.Find("Background");
            ((RectTransform)bg).sizeDelta = new Vector2(44, 44); ((RectTransform)bg).anchoredPosition = new Vector2(22, -25);
            bg.GetComponent<Image>().color = Palette.GroundDetail;
            var check = bg.Find("Checkmark").GetComponent<Image>();
            check.color = Palette.AccentXP;
            ((RectTransform)check.transform).sizeDelta = new Vector2(28, 28);
            var lbl = go.transform.Find("Label"); if (lbl) Object.DestroyImmediate(lbl.gameObject);
            var t = go.GetComponent<Toggle>(); var c = t.colors; c.highlightedColor = Palette.Gold; c.selectedColor = Palette.Gold; t.colors = c;
            return t;
        }

        private static TMPro.TMP_Dropdown MakeDropdown(Transform parent, Vector2 pos)
        {
            var go = TMPro.TMP_DefaultControls.CreateDropdown(new TMPro.TMP_DefaultControls.Resources());
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform; rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(380, 50);
            go.GetComponent<Image>().color = Palette.CharacterSecondary;
            foreach (var t in go.GetComponentsInChildren<TMPro.TMP_Text>(true)) { t.font = Font; t.fontSize = 26; t.color = Palette.Shadow; }
            var template = go.transform.Find("Template");
            template.GetComponent<Image>().color = Palette.Shadow;
            ((RectTransform)template).sizeDelta = new Vector2(0, 300);
            var item = go.transform.Find("Template/Viewport/Content/Item");
            ((RectTransform)item).sizeDelta = new Vector2(0, 40);
            foreach (var t in template.GetComponentsInChildren<TMPro.TMP_Text>(true)) t.color = Palette.Text;
            // No default-gray/white left in the dropdown (scorecard palette scan).
            item.Find("Item Background").GetComponent<Image>().color = Palette.Ground;
            item.Find("Item Checkmark").GetComponent<Image>().color = Palette.AccentXP;
            go.transform.Find("Arrow").GetComponent<Image>().color = Palette.Shadow;
            var handle = template.Find("Scrollbar/Sliding Area/Handle");
            if (handle) handle.GetComponent<Image>().color = Palette.CharacterSecondary;
            var sbBg = template.Find("Scrollbar");
            if (sbBg) sbBg.GetComponent<Image>().color = Palette.Shadow;
            template.Find("Viewport").GetComponent<Image>().color = Palette.Shadow; // mask graphic
            var d = go.GetComponent<TMPro.TMP_Dropdown>(); var c = d.colors; c.highlightedColor = Palette.Gold; c.selectedColor = Palette.Gold; d.colors = c;
            return d;
        }

        private static void Stretch(RectTransform rt) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; }
        private static void Center(RectTransform rt, Vector2 pos, Vector2 size) { rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.anchoredPosition = pos; rt.sizeDelta = size; }
        private static void EnsureFolder(string parent, string name) { if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name); }
    }

}
#endif
