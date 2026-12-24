using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 家中右侧账本与独立商店。所有文字都是实时 TMP，旧纸只做底图。
public class HomeLedgerView
{
    private static readonly Color Ink = new Color32(49, 35, 23, 255);
    private static readonly Color HealthyInk = new Color32(56, 75, 48, 255);
    private static readonly Color WarningInk = new Color32(139, 43, 30, 255);
    private static readonly Color LineInk = new Color32(107, 79, 48, 180);
    private static readonly Color Olive = new Color32(80, 82, 49, 255);
    private static readonly Color Cream = new Color32(240, 219, 176, 255);

    private readonly RectTransform canvas;
    private readonly TMP_FontAsset font;
    private readonly Texture paper;
    private readonly Texture circle;
    private readonly Texture portraitBoard;
    private readonly Texture landscapeBoard;
    private CanvasGroup ledgerGroup;
    private GameObject modal;
    private TMP_Text date, hunger, thirst, body, balance, eventText, nightNeed;
    private TMP_Text foodStock, waterStock, medicineStock, shopBalance;
    private readonly TMP_Text[] shopStock = new TMP_Text[3];
    private readonly Button[] purchases = new Button[3];

    public Button OpenShop { get; private set; }
    public Button CloseShop { get; private set; }
    public Button NextDay { get; private set; }
    public Button UseMedicine { get; private set; }
    public Button BuyButton(FamilySupply supply) => purchases[(int)supply];
    public bool IsShopOpen => modal.activeSelf;

    public HomeLedgerView(RectTransform canvas, TMP_FontAsset font, Texture paper, Texture circle, Texture portraitBoard, Texture landscapeBoard)
    {
        this.canvas = canvas;
        this.font = font;
        this.paper = paper;
        this.circle = circle;
        this.portraitBoard = portraitBoard;
        this.landscapeBoard = landscapeBoard;
        BuildLedger();
        BuildShop();
    }

    private void BuildLedger()
    {
        RectTransform board = Board("FamilyLedger", canvas, new Vector2(490, 826), Vector2.zero);
        board.anchorMin = board.anchorMax = new Vector2(1f, .5f);
        board.anchoredPosition = new Vector2(-276, 55);
        ledgerGroup = board.gameObject.AddComponent<CanvasGroup>();
        Text(board, "Location", "家中", new Vector2(-169, 344), new Vector2(132, 64), 50, Ink, true);
        date = Text(board, "HomeDate", "", new Vector2(91, 344), new Vector2(246, 44), 29, Ink);
        Line(board, "TitleRule", new Vector2(0, 299), new Vector2(420, 2));
        Plaque(board, "FamilyTitle", "家庭情况", new Vector2(0, 258), new Vector2(380, 55), 34);

        string[] categories = { "食物", "饮水", "身体" };
        for (int i = 0; i < 3; i++)
            Text(board, "StatusCategory" + i, categories[i], new Vector2(-140 + i * 140, 190), new Vector2(132, 39), 31, Ink);
        hunger = Text(board, "FoodStatus", "", new Vector2(-140, 145), new Vector2(132, 46), 36, HealthyInk, true);
        thirst = Text(board, "WaterStatus", "", new Vector2(0, 145), new Vector2(132, 46), 36, HealthyInk, true);
        body = Text(board, "BodyStatus", "", new Vector2(140, 145), new Vector2(132, 46), 36, HealthyInk, true);
        Line(board, "StatusDivider1", new Vector2(-70, 165), new Vector2(1, 86));
        Line(board, "StatusDivider2", new Vector2(70, 165), new Vector2(1, 86));
        eventText = Text(board, "NightEvent", "", new Vector2(-70, 89), new Vector2(270, 44), 22, Ink);
        eventText.enableWordWrapping = false;
        UseMedicine = MakeButton(board, "UseMedicineButton", "使用药品", new Vector2(140, 90), new Vector2(126, 40), 22, true);
        Line(board, "StatusRule", new Vector2(0, 55), new Vector2(420, 2));

        balance = Text(board, "Balance", "", new Vector2(0, 12), new Vector2(416, 83), 36, Ink, true);
        Line(board, "BalanceRule", new Vector2(0, -50), new Vector2(420, 2));
        RectTransform stockTag = Rect("StockTag", board, new Vector2(-155, -93), new Vector2(110, 45));
        Panel(stockTag, "StockTagEdge", Vector2.zero, stockTag.sizeDelta, new Color32(111, 75, 42, 255), false);
        TexturePanel(stockTag, "StockTagPaper", new Vector2(0, 1), new Vector2(104, 39), paper, new Color32(204, 173, 123, 255));
        Text(stockTag, "StockTagLabel", "库存", Vector2.zero, stockTag.sizeDelta, 28, Ink, true);

        foodStock = Text(board, "FoodStock", "", new Vector2(-140, -151), new Vector2(135, 42), 27, Ink);
        waterStock = Text(board, "WaterStock", "", new Vector2(0, -151), new Vector2(135, 42), 27, Ink);
        medicineStock = Text(board, "MedicineStock", "", new Vector2(140, -151), new Vector2(135, 42), 27, Ink);
        Line(board, "StockDivider1", new Vector2(-70, -151), new Vector2(1, 40));
        Line(board, "StockDivider2", new Vector2(70, -151), new Vector2(1, 40));
        Line(board, "StockRule", new Vector2(0, -184), new Vector2(420, 2));
        nightNeed = Text(board, "HomeSummary", "今晚消耗：食物1份、水1份", new Vector2(0, -217), new Vector2(426, 41), 24, Ink);

        OpenShop = MakeButton(board, "BuySupplyButton", "购买物资", new Vector2(0, -280), new Vector2(388, 64), 32, true);
        NextDay = MakeButton(board, "NextDayButton", "开始下一天工作  →", new Vector2(0, -357), new Vector2(414, 69), 30, false);
    }

    private void BuildShop()
    {
        RectTransform overlay = Rect("FamilyShopModal", canvas, Vector2.zero, Vector2.zero);
        overlay.anchorMin = Vector2.zero;
        overlay.anchorMax = Vector2.one;
        overlay.offsetMin = overlay.offsetMax = Vector2.zero;
        Image dim = overlay.gameObject.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, .52f);
        dim.raycastTarget = true; // 暗幕只拦截点击，不绑定任何关闭操作。
        modal = overlay.gameObject;
        RectTransform board = Board("ShopBoard", overlay, new Vector2(888, 610), Vector2.zero);
        Text(board, "ShopTitle", "购买物资", new Vector2(-250, 225), new Vector2(322, 65), 51, Ink, true);
        CloseShop = MakeButton(board, "CloseShopButton", "×", new Vector2(360, 226), new Vector2(65, 62), 40, true);
        Line(board, "ShopTitleRule", new Vector2(0, 174), new Vector2(780, 2));
        shopBalance = Text(board, "ShopBalance", "", new Vector2(0, 121), new Vector2(760, 92), 42, Ink, true);
        Line(board, "ShopBalanceRule", new Vector2(0, 62), new Vector2(780, 2));

        string[] names = { "食物", "水", "药品" };
        string[] buttons = { "BuyFoodButton", "BuyWaterButton", "BuyMedicineButton" };
        for (int i = 0; i < names.Length; i++)
        {
            float y = 8f - i * 104f;
            FamilySupply item = (FamilySupply)i;
            RectTransform iconRect = Rect(names[i] + "Icon", board, new Vector2(-345, y), new Vector2(64, 64));
            HomeSupplyIcon.Draw(iconRect, item, Ink);

            Text(board, "ShopItem" + i, names[i], new Vector2(-249, y), new Vector2(114, 65), 39, Ink, true);
            string unit = i == 2 ? "盒" : "份";
            Text(board, "ShopPrice" + i, WorkdaySummary.PriceFor(item) + "元/" + unit,
                new Vector2(-78, y), new Vector2(156, 59), 34, Ink);
            shopStock[i] = Text(board, "ShopStock" + i, "", new Vector2(115, y), new Vector2(194, 60), 32, Ink);
            purchases[i] = MakeButton(board, buttons[i], "购买", new Vector2(310, y), new Vector2(143, 59), 29, true);
            if (i < 2) Line(board, "ShopRowRule" + i, new Vector2(0, y - 53), new Vector2(780, 1.5f));
        }
        foreach (float x in new[] { -165f, 17f, 220f })
            Line(board, "ShopColumnRule", new Vector2(x, -94), new Vector2(1.5f, 310));
        Line(board, "ShopBottomRule", new Vector2(0, -252), new Vector2(780, 2));
        modal.SetActive(false);
    }

    public void SetShopOpen(bool open)
    {
        modal.SetActive(open);
        ledgerGroup.interactable = !open;
        ledgerGroup.blocksRaycasts = !open;
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(open ? CloseShop.gameObject : OpenShop.gameObject);
    }

    public void Refresh(string completedDate, int money, bool inputAllowed)
    {
        date.text = completedDate;
        hunger.text = new[] { "饱腹", "饥饿", "饥荒" }[WorkdayProgress.Hunger];
        thirst.text = new[] { "正常", "口渴", "脱水" }[WorkdayProgress.Thirst];
        body.text = WorkdayProgress.IsSick ? "生病" : "健康";
        hunger.color = WorkdayProgress.Hunger == 0 ? HealthyInk : WarningInk;
        thirst.color = WorkdayProgress.Thirst == 0 ? HealthyInk : WarningInk;
        body.color = WorkdayProgress.IsSick ? WarningInk : HealthyInk;
        eventText.text = WorkdayProgress.NightEventText ?? "";
        UseMedicine.gameObject.SetActive(WorkdayProgress.IsSick);
        Enable(UseMedicine, inputAllowed && WorkdayProgress.IsSick && WorkdayProgress.MedicineStock > 0);
        balance.text = shopBalance.text = $"余额  <size=165%>{money}</size> 元";
        foodStock.text = $"食物 {WorkdayProgress.FoodStock}份";
        waterStock.text = $"水 {WorkdayProgress.WaterStock}份";
        medicineStock.text = $"药品 {WorkdayProgress.MedicineStock}盒";
        nightNeed.color = WorkdayProgress.FoodStock == 0 || WorkdayProgress.WaterStock == 0 ? WarningInk : Ink;

        for (int i = 0; i < 3; i++)
        {
            FamilySupply supply = (FamilySupply)i;
            shopStock[i].text = $"库存 {WorkdayProgress.StockFor(supply)}" + (i == 2 ? "盒" : "份");
            Enable(purchases[i], inputAllowed && money >= WorkdaySummary.PriceFor(supply));
        }
        Enable(OpenShop, inputAllowed);
        Enable(NextDay, inputAllowed);
        Enable(CloseShop, inputAllowed);
    }

    private static void Enable(Button button, bool enabled)
    {
        button.interactable = enabled;
        CanvasGroup group = button.GetComponent<CanvasGroup>();
        group.alpha = enabled ? 1f : .48f;
    }

    private RectTransform Board(string name, RectTransform parent, Vector2 size, Vector2 position)
    {
        RectTransform board = Rect(name, parent, position, size);
        bool portrait = name == "FamilyLedger";
        Texture skin = portrait ? portraitBoard : landscapeBoard;
        if (skin != null)
        {
            // 仅截取透明边距之外的夹板区域，所有字、分隔线和交互控件仍是独立 UI。
            RawImage art = TexturePanel(board, "ClipboardArt", Vector2.zero, size, skin, Color.white);
            art.uvRect = portrait
                ? new Rect(21f / 966f, 23f / 1629f, 925f / 966f, 1583f / 1629f)
                : new Rect(17f / 1513f, 17f / 1039f, 1479f / 1513f, 1005f / 1039f);
            return board;
        }
        Panel(board, "CastShadow", new Vector2(7, -9), size + new Vector2(8, 8), new Color32(17, 12, 9, 150), false);
        TexturePanel(board, "OldBoard", Vector2.zero, size, paper, new Color32(129, 91, 70, 255));
        Panel(board, "InnerEdge", Vector2.zero, size - new Vector2(14, 14), new Color32(75, 45, 28, 255), false);
        TexturePanel(board, "AgedPaper", Vector2.zero, size - new Vector2(30, 30), paper, new Color32(245, 225, 198, 255));
        Panel(board, "TopBevel", new Vector2(0, size.y * .5f - 4f), new Vector2(size.x - 12f, 3), new Color32(170, 116, 65, 255), false);
        Panel(board, "LeftBevel", new Vector2(-size.x * .5f + 4f, 0), new Vector2(3, size.y - 12f), new Color32(154, 100, 54, 255), false);
        foreach (float side in new[] { -1f, 1f })
        {
            Vector2 pin = new Vector2(side * (size.x * .5f - 22f), size.y * .5f - 20f);
            TexturePanel(board, "PinShadow", pin + new Vector2(2, -3), new Vector2(24, 24), circle, new Color32(60, 36, 18, 225));
            TexturePanel(board, "BrassPin", pin, new Vector2(20, 20), circle, new Color32(142, 102, 44, 255));
            TexturePanel(board, "PinHighlight", pin + new Vector2(-3, 4), new Vector2(10, 10), circle, new Color32(214, 166, 83, 255));
        }
        return board;
    }

    private void Plaque(RectTransform parent, string name, string content, Vector2 pos, Vector2 size, float fontSize)
    {
        RectTransform plaque = Rect(name, parent, pos, size);
        Panel(plaque, "Rim", Vector2.zero, size, new Color32(99, 76, 48, 255), false);
        TexturePanel(plaque, "Surface", Vector2.zero, size - new Vector2(7, 7), paper, Olive);
        Text(plaque, "Label", content, Vector2.zero, size - new Vector2(12, 6), fontSize, Cream, true);
    }

    private Button MakeButton(RectTransform parent, string name, string content, Vector2 pos, Vector2 size, float fontSize, bool dark)
    {
        RectTransform rect = Rect(name, parent, pos, size);
        Image hit = rect.gameObject.AddComponent<Image>();
        hit.color = dark ? new Color32(102, 78, 48, 255) : new Color32(128, 88, 51, 255);
        hit.raycastTarget = true;
        // 只缩放装饰层，不缩放用来接收指针的按钮本体。
        RectTransform visual = Rect("ButtonVisual", rect, Vector2.zero, size);
        RawImage surface = TexturePanel(visual, "ButtonSurface", Vector2.zero, size - new Vector2(8, 8), paper,
            dark ? Olive : new Color32(219, 181, 128, 255));
        Image bevel = Panel(visual, "ButtonBevel", new Vector2(0, size.y * .5f - 4), new Vector2(size.x - 12, 2),
            dark ? new Color32(157, 144, 91, 255) : Cream, false);
        TMP_Text label = Text(visual, "Label", content, Vector2.zero, size - new Vector2(12, 7), fontSize, dark ? Cream : Ink, true);
        rect.gameObject.AddComponent<CanvasGroup>();
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = hit;
        // 默认颜色过渡只作用在被纸纹挡住的边框，改为正面反馈。
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        rect.gameObject.AddComponent<HomeButtonFeedback>().Initialize(button, visual, hit, surface, bevel, label, dark);
        return button;
    }

    private void Line(RectTransform parent, string name, Vector2 position, Vector2 size)
    {
        Panel(parent, name, position, size, LineInk, false);
    }

    private static RectTransform Rect(string name, RectTransform parent, Vector2 position, Vector2 size)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.layer = parent.gameObject.layer;
        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    private static Image Panel(RectTransform parent, string name, Vector2 pos, Vector2 size, Color color, bool raycast)
    {
        Image panel = Rect(name, parent, pos, size).gameObject.AddComponent<Image>();
        panel.color = color;
        panel.raycastTarget = raycast;
        return panel;
    }

    private static RawImage TexturePanel(RectTransform parent, string name, Vector2 pos, Vector2 size, Texture texture, Color tint)
    {
        RawImage image = Rect(name, parent, pos, size).gameObject.AddComponent<RawImage>();
        image.texture = texture;
        image.color = tint;
        image.raycastTarget = false;
        return image;
    }

    private TMP_Text Text(RectTransform parent, string name, string text, Vector2 pos, Vector2 size, float fontSize, Color color, bool bold = false)
    {
        TextMeshProUGUI label = Rect(name, parent, pos, size).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.text = text;
        label.color = color;
        label.fontSize = fontSize;
        label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
        label.alignment = TextAlignmentOptions.Center;
        label.enableWordWrapping = false;
        label.raycastTarget = false;
        return label;
    }
}
