using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace AnKhe.Editor
{
    public static partial class SetupAnKheGameScene
    {
        private static readonly Color Brown = new Color32(123, 74, 45, 255);
        private static readonly Color Indigo = new Color32(59, 76, 102, 255);
        private static readonly Color Teal = new Color32(39, 84, 82, 255);
        private static readonly Color Sage = new Color32(102, 141, 116, 255);
        private static readonly Color Cream = new Color32(231, 214, 172, 255);
        private static readonly Color Gold = new Color32(214, 159, 67, 255);
        private static readonly Color Paper = new Color32(247, 233, 200, 255);
        private static readonly Color ShadowTone = new Color32(74, 66, 84, 105);
        private static readonly Vector2 Center = new(0.5f, 0.5f);
        private static readonly Vector2 TopLeft = new(0f, 1f);
        private static readonly Vector2 Top = new(0.5f, 1f);
        private static readonly Vector2 TopRight = Vector2.one;
        private static Font font;

        private static void BuildUI(GameManager game)
        {
            var root = new GameObject("Game Interface", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            game.startMenu = BuildMenu(root.transform);
            game.hud = BuildHUD(root.transform);
            game.gameOver = BuildSummary(root.transform);
            game.hud.gameObject.SetActive(false);
            game.gameOver.gameObject.SetActive(false);
        }

        private static StartMenuUI BuildMenu(Transform root)
        {
            var menu = FillRoot(root, "Start Menu").gameObject.AddComponent<StartMenuUI>();
            var group = menu.transform;
            Wash(group, new Color32(29, 59, 54, 37));

            var hero = Box(group, "Bird and Rider", Center, 378, 12, 780, 620);
            var wing = Artwork(hero, "Flight Wing", "bird_wing.png", Center, -132, 74, 640, 434);
            wing.rectTransform.localRotation = Quaternion.Euler(0, 0, -35f);
            wing.color = new Color32(199, 220, 206, 255);
            Artwork(hero, "Rider", "bird_rider_body.png", Center, 21, -19, 760, 515);

            var score = Plaque(group, "High Score", TopRight, -146, -64, 234, 58, Paper, Teal);
            Artwork(score, "Starfruit", "starfruit_item.png", Center, -84, 0, 35, 35);
            menu.best = Label(score, "Best Score", "Kỷ lục  0", 22, Teal, FontStyle.Bold, TextAnchor.MiddleLeft,
                Center, 18, 0, 150, 45);

            var paper = Plaque(group, "Title Parchment", Center, -450, 6, 555, 565, Paper, Brown);
            Rule(paper, 0, 244, 445);
            Artwork(paper, "Starfruit Seal", "starfruit_item.png", Center, 0, 244, 59, 59);
            Label(paper, "Title First Line", "ĂN KHẾ", 80, Teal, FontStyle.Bold, TextAnchor.MiddleCenter,
                Center, 0, 162, 510, 105);
            Label(paper, "Title Second Line", "TRẢ VÀNG", 77, Teal, FontStyle.Bold, TextAnchor.MiddleCenter,
                Center, 0, 80, 508, 104);
            Rule(paper, 0, 14, 160);
            Label(paper, "Gameplay", "Bay qua tán khế và vách đá.\nNhặt vàng, giữ túi nhẹ.", 24, Brown,
                FontStyle.Normal, TextAnchor.MiddleCenter, Center, 0, -42, 455, 76);
            menu.keyboard = Action(paper, "Keyboard Mode", "Chơi bằng bàn phím", "Space hoặc click", -130, Teal, 453);
            menu.webcam = Action(paper, "Webcam Mode", "Chơi bằng tay", "Webcam · Rối dây", -213, Indigo, 453);
            return menu;
        }

        private static GameHUD BuildHUD(Transform root)
        {
            var hud = FillRoot(root, "Flight HUD").gameObject.AddComponent<GameHUD>();
            var group = hud.transform;
            var score = Plaque(group, "Score Card", TopLeft, 100, -50, 142, 58, Paper, Teal);
            Artwork(score, "Starfruit", "starfruit_item.png", Center, -42, 0, 37, 37);
            hud.score = Label(score, "Score", "0", 29, Teal, FontStyle.Bold, TextAnchor.MiddleLeft,
                Center, 27, 0, 78, 43);

            var bag = Plaque(group, "Bag Card", Top, 0, -50, 334, 58, Paper, Teal);
            Artwork(bag, "Bag Icon", "bag_icon.png", Center, -139, 0, 39, 39);
            Label(bag, "Bag Label", "BAG", 18, Teal, FontStyle.Bold, TextAnchor.MiddleLeft,
                Center, -91, 0, 48, 35);
            var track = Block(bag, "Bag Track", new Color32(75, 52, 34, 51), Center, 47, 0, 207, 13);
            hud.fill = Block(track.rectTransform, "Bag Fill", Sage, Center, 0, 0, 207, 13);
            hud.fill.sprite = WhiteSprite();
            hud.fill.type = Image.Type.Filled;
            hud.fill.fillMethod = Image.FillMethod.Horizontal;

            var mode = Plaque(group, "Mode Card", TopRight, -220, -50, 118, 58, Paper, Teal);
            hud.mode = Label(mode, "Selected Input", "[SPACE]", 18, Teal, FontStyle.Bold, TextAnchor.MiddleCenter,
                Center, 0, 0, 112, 50);
            var pause = Box(group, "Pause Placement", TopRight, -94, -50, 118, 58);
            hud.pause = Action(pause, "Pause", "Tạm dừng", "", 0, Teal, 118, 58);

            var link = Plaque(group, "Tracker Status", TopRight, -156, -108, 240, 39, Paper, Teal);
            hud.connection = Label(link, "Connection", "Đang chờ HandTracker…", 16, Teal, FontStyle.Bold,
                TextAnchor.MiddleCenter, Center, 0, 0, 230, 32);

            var help = Plaque(group, "Flight Hint", new Vector2(0.5f, 0f), 0, 69, 542, 58, Paper, Brown);
            hud.hint = Label(help, "Input Instructions", "", 22, Teal, FontStyle.Bold, TextAnchor.MiddleCenter,
                Center, 0, 0, 520, 50);

            var overlay = FillRoot(group, "Pause Overlay");
            Wash(overlay, new Color32(25, 48, 49, 142));
            var pausePanel = Plaque(overlay, "Pause Parchment", Center, 0, 0, 475, 330, Paper, Brown);
            Label(pausePanel, "Pause Title", "Tạm dừng", 52, Teal, FontStyle.Bold, TextAnchor.MiddleCenter,
                Center, 0, 100, 420, 80);
            Rule(pausePanel, 0, 46, 162);
            hud.resume = Action(pausePanel, "Resume", "Tiếp tục", "Esc", -16, Teal, 376);
            hud.menu = Action(pausePanel, "Back to Menu", "Đổi chế độ", "", -100, Indigo, 376);
            hud.pausePanel = overlay.gameObject;
            hud.pausePanel.SetActive(false);
            return hud;
        }

        private static GameOverUI BuildSummary(Transform root)
        {
            var screen = FillRoot(root, "Game Over").gameObject.AddComponent<GameOverUI>();
            Wash(screen.transform, new Color32(25, 48, 49, 124));
            var paper = Plaque(screen.transform, "Result Parchment", Center, 46, 0, 500, 492, Paper, Brown);
            Artwork(paper, "Starfruit Seal", "starfruit_item.png", Center, 0, 202, 55, 55);
            Label(paper, "Summary Title", "Hết lượt bay", 49, Teal, FontStyle.Bold, TextAnchor.MiddleCenter,
                Center, 0, 139, 444, 74);
            Rule(paper, 0, 90, 280);
            screen.points = Label(paper, "Final Score", "0", 73, Teal, FontStyle.Bold, TextAnchor.MiddleCenter,
                Center, 0, 38, 280, 90);
            screen.best = Label(paper, "High Score", "Kỷ lục  0", 22, Brown, FontStyle.Normal, TextAnchor.MiddleCenter,
                Center, 0, -24, 360, 41);
            screen.record = Label(paper, "New Record", "Kỷ lục mới!", 21, Teal, FontStyle.Bold, TextAnchor.MiddleCenter,
                Center, 0, -61, 380, 32);
            screen.retry = Action(paper, "Retry", "Chơi lại", "Space", -120, Teal, 404);
            screen.changeMode = Action(paper, "Change Mode", "Đổi chế độ", "", -197, Indigo, 404, 61);
            return screen;
        }

        private static RectTransform Box(Transform parent, string name, Vector2 anchor, float x, float y,
            float width, float height)
        {
            var box = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            box.SetParent(parent, false);
            box.anchorMin = box.anchorMax = anchor;
            box.anchoredPosition = new Vector2(x, y);
            box.sizeDelta = new Vector2(width, height);
            return box;
        }

        private static RectTransform FillRoot(Transform parent, string name)
        {
            var rect = Box(parent, name, Center, 0, 0, 0, 0);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            return rect;
        }

        private static Image Tint(RectTransform box, Color color)
        {
            var image = box.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Image Block(Transform parent, string name, Color color, Vector2 anchor, float x, float y,
            float w, float h) => Tint(Box(parent, name, anchor, x, y, w, h), color);

        private static void Wash(Transform parent, Color color) => Tint(FillRoot(parent, "Screen Tint"), color);

        private static RectTransform Plaque(Transform parent, string name, Vector2 anchor, float x, float y,
            float w, float h, Color paper, Color rim)
        {
            var rect = Box(parent, name, anchor, x, y, w, h);
            Block(rect, "Paper Shadow", ShadowTone, Center, 3, -6, w + 3, h + 3);
            Block(rect, "Border", rim, Center, 0, 0, w, h);
            Block(rect, "Parchment", paper, Center, 0, 0, w - 4, h - 4);
            return rect;
        }

        private static void Rule(Transform parent, float x, float y, float width)
            => Block(parent, "Gold Rule", Gold, Center, x, y, width, 2);

        private static Image Artwork(Transform parent, string name, string file, Vector2 anchor, float x, float y,
            float w, float h)
        {
            var image = Block(parent, name, Color.white, anchor, x, y, w, h);
            image.sprite = Art(file);
            image.preserveAspect = true;
            return image;
        }

        private static Text Label(Transform parent, string name, string content, int size, Color color,
            FontStyle style, TextAnchor alignment, Vector2 anchor, float x, float y, float w, float h)
        {
            var text = Box(parent, name, anchor, x, y, w, h).gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.fontStyle = style;
            text.color = color;
            text.alignment = alignment;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            text.text = content;
            return text;
        }

        private static Button Action(Transform parent, string name, string title, string detail, float y, Color color,
            float width, float height = 70)
        {
            var rect = Box(parent, name, Center, 0, y, width, height);
            var image = Tint(rect, color);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = new Color32(236, 243, 222, 255);
            colors.selectedColor = new Color32(236, 243, 222, 255);
            colors.pressedColor = new Color32(187, 194, 178, 255);
            button.colors = colors;
            float x = detail.Length == 0 ? 0f : 18f;
            float labelWidth = detail.Length == 0 ? width - 6f : width - 35f;
            var alignment = detail.Length == 0 ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            int size = width < 150 ? 18 : 25;
            Label(rect, "Button Label", title, size, Paper, FontStyle.Bold, alignment,
                detail.Length == 0 ? Center : new Vector2(0, 0.5f),
                detail.Length == 0 ? 0 : labelWidth / 2 + x, detail.Length == 0 ? 0 : 12, labelWidth, 34);
            if (detail.Length > 0)
                Label(rect, "Control Hint", detail, 16, Cream, FontStyle.Normal, TextAnchor.MiddleLeft,
                    new Vector2(0, 0.5f), labelWidth / 2 + x, -15, labelWidth, 26);
            return button;
        }

        private static Sprite WhiteSprite()
        {
            const string path = SpriteFolder + "solid.png";
            var sprite = Art("solid.png");
            if (sprite != null) return sprite;
            var texture = new Texture2D(2, 2);
            texture.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white });
            texture.Apply();
            System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.SaveAndReimport();
            return Art("solid.png");
        }
    }
}
