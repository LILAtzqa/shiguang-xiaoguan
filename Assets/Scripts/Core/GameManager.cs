using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 第一章全部流程。相机、Canvas、EventSystem、所有物体都在运行时创建，
/// 场景里只需要有一个空物体挂着这个脚本（Bootstrap 会自动挂）。
/// </summary>
public class GameManager : MonoBehaviour
{
    public const int COLS = 20;
    public const int ROWS = 11;

    public static GameManager I;

    // ---------- 地图 ----------
    // 餐厅：两张桌，每张四把椅子（一边一把）。上方 K 通厨房，下方 D 通巷子
    static readonly string[] DiningMap =
    {
        "######KK############",
        "#..................#",
        "#......C...........#",
        "#....CTT...........#",
        "#.....TTC..........#",
        "#.....C........C...#",
        "#............CTT...#",
        "#.............TTC..#",
        "#.............C....#",
        "#..........FFFF....#",
        "#########DD#########",
    };

    // 厨房：灶台在左上，右边一排案台。下方 K 回餐厅
    static readonly string[] KitchenMap =
    {
        "####################",
        "#..S.....AAAAAAB...#",
        "#................G.#",
        "#..................#",
        "#.AA............AA.#",
        "#.AA............AA.#",
        "#.......APPA.......#",
        "#..................#",
        "#.............T....#",
        "#.X..............X.#",
        "######KK############",
    };

    // 第一章：冬天，五个摊，巷口是枯树和雪堆
    static readonly string[] AlleyMap =
    {
        "####################",
        "#.V...V...V...V...V#",
        "#.1...2...3...4...5#",
        "#..................#",
        "#.....y......y.....#",
        "#..................#",
        "#..................#",
        "#.....s......s.....#",
        "#..................#",
        "#.X..............X.#",
        "#########DD#########",
    };

    // 第二章：春天，八个摊，巷子两边种了树
    static readonly string[] AlleyMap2 =
    {
        "####################",
        "#.V...V...V...V...V#",
        "#.1...2...3...4...5#",
        "#..................#",
        "#.XX..V...V...V....#",
        "#.XX..6...7...8....#",
        "#..................#",
        "#.....Y......Y.....#",
        "#..Y....U...U...Y..#",
        "#.X..............X.#",
        "#########DD#########",
    };

    // 第三章的厨房：两口灶、堂食台、外卖台、冷盘台、冰箱
    static readonly string[] KitchenMap3 =
    {
        "####################",
        "#..S.Z...AAAAAAB...#",
        "#................G.#",
        "#..................#",
        "#......PP..QQ......#",
        "#..................#",
        "#.L..............R.#",
        "#..................#",
        "#..................#",
        "#.X..............X.#",
        "######KK############",
    };

    // 第三章的巷子：两排各五个摊
    static readonly string[] AlleyMap3 =
    {
        "####################",
        "#.V...V...V...V...V#",
        "#.1...2...3...4...5#",
        "#..................#",
        "#.V...V...V...V...V#",
        "#.9...0...6...7...8#",
        "#..................#",
        "#..Y............Y..#",
        "#.X..............X.#",
        "#.X..............X.#",
        "#########DD#########",
    };

    /// <summary>
    /// 第四章的巷子：秋。树黄了，叶子扫成堆，巷口挂起灯笼。
    /// 摊子少了两个——节前，人都回家去了。
    /// </summary>
    static readonly string[] AlleyMap4 =
    {
        "####################",
        "#.V...V...V...V...V#",
        "#.1...2...3...4...5#",
        "#..................#",
        "#..Y....l...l...Y..#",
        "#.V...V...V........#",
        "#.6...7...8........#",
        "#..........l.......#",
        "#.....Y......Y.....#",
        "#.X..............X.#",
        "#########DD#########",
    };

    public enum Room { Dining, Kitchen, Alley }

    // ---------- 世界 ----------
    Transform worldRoot;
    Transform customerRoot;
    PlayerController player;
    string[] grid;
    SpriteRenderer marker;
    readonly Dictionary<Vector2Int, GameObject> props = new Dictionary<Vector2Int, GameObject>();

    // ---------- UI ----------
    Canvas canvas;
    DialogueUI dialogue;
    CookUI cook;
    Text promptText;
    Text toastText;
    Text moneyText;
    readonly Image[] hudIcons = new Image[Lines.BasketSize];
    readonly Text[] hudCounts = new Text[Lines.BasketSize];

    class Slot
    {
        public char item;
        public int count;
    }

    readonly List<Slot> basket = new List<Slot>();

    // 灶房的食材柜：存进去的料做菜时直接用，不占篮子
    readonly List<Slot> pantry = new List<Slot>();
    const int PantryTypes = 10;
    const int PantryMax = 99;
    const int CookSlots = 10;
    static readonly char[] IngredientOrder = { 'n', 'g', 'o', 'e', 'm', 'b', 'c', 'M', 'u', 'x' };

    readonly int[] visits = new int[3];
    RectTransform captionRoot;
    RectTransform policyRoot;
    Text captionText;
    Text captionCite;
    Text policyText;
    Text policyCite;
    public Image fadeImage;
    Coroutine toastCo;

    Sprite spVeg, spNoodle, spOnion, spEgg, spMeat, spBean, spChili, spBeef;

    // ---------- 状态 ----------
    Room room = Room.Dining;
    bool hasDish;
    bool served;
    bool busy;
    int money = Lines.StartMoney;

    // ---------- 碗 ----------
    // 手上只能端一碗；多做的放灶房的出餐台上，服务员从台上取。
    class Bowl
    {
        public string name;
        public int quality;
        public int price;
        public bool packed;
        public bool cold;
    }

    const int PassSlots = 2;

    readonly List<Bowl> dinePass = new List<Bowl>();
    readonly List<Bowl> deliveryPass = new List<Bowl>();
    readonly List<GameObject> passSprites = new List<GameObject>();
    Bowl carrying;
    GameObject carrySprite;

    bool HasDish => carrying != null;
    GameObject bowl;

    // ---------- 第三章 ----------
    const float OrderLimit = 70f;

    Transform fanSprite;

    float rating = 4.6f;
    int ice;
    float iceTimer;
    bool hasChef;
    bool hasPacker;
    float orderTimer = 12f;
    readonly List<Order> orders = new List<Order>();
    PackUI packUI;
    ColdUI coldUI;

    // 外卖单的进度条
    readonly RectTransform[] orderRows = new RectTransform[2];
    readonly Text[] orderTexts = new Text[2];
    readonly Image[] orderFills = new Image[2];

    class Order
    {
        public string dish;
        public int pay;
        public float left;
    }

    // ---------- 章节 ----------
    int chapter = 1;
    bool hasWaiter;
    bool hasHostess;
    float waiterTimer;
    float hostessTimer;

    // 第一章巷子的雪声：0.1 倍速
    const float Chapter1SnowPitch = 0.1f;

    // ---------- 第四章：合桌 / 打烊 ----------

    /// <summary>一家人占一张桌子。四个人，四碗，吃完算一桌，另给合桌加成。</summary>
    class Party
    {
        public int total;
        public int remaining;
        public int paid;
        public bool anyLeft;
        public bool anyWrong;
    }

    readonly List<Party> parties = new List<Party>();
    int tablesDone;
    int partiesDone;
    int singlesServedSinceParty;
    bool goalAnnounced;
    bool partyIntroShown;
    SignUI signUI;
    FinaleUI finaleUI;

    bool Chapter4GoalMet => chapter == 4 && tablesDone >= Chapter4.GoalTables && partiesDone >= Chapter4.GoalParties;

    // 两张四仙桌，各四把椅子
    static readonly Vector2Int[][] TableSeats =
    {
        new[] { new Vector2Int(8, 6), new Vector2Int(7, 8), new Vector2Int(6, 5), new Vector2Int(5, 7) },
        new[] { new Vector2Int(13, 4), new Vector2Int(15, 5), new Vector2Int(14, 2), new Vector2Int(16, 3) },
    };

    int Goal => chapter == 1 ? Lines.GoalCoins
              : chapter == 2 ? Chapter2.GoalCoins
              : chapter == 3 ? Chapter3.GoalCoins
              : 0;                       // 第四章不看钱，看桌数

    // 存钱罐在灶房的角落
    static readonly Vector2Int PiggyCell = new Vector2Int(14, 2);

    // ---------- 客人 / 存钱罐 ----------
    class Customer
    {
        public int color;
        public string want;
        public Vector2Int seat;
        public GameObject go;
        public Text label;
        public Text quote;
        public bool seated;
        public bool regular;

        public float patience;
        public float patienceMax;
        public GameObject barBack;
        public GameObject barFill;
        public Party party;
    }

    readonly List<Customer> customers = new List<Customer>();
    float spawnTimer = 2.5f;
    int coins;
    bool storyDone;
    bool cardOpen;
    SpriteRenderer pig;
    Image blurImage;
    Text piggyText;
    Image tintImage;
    SpriteRenderer glow;
    RectTransform titleRoot;
    Text titleHint;
    bool titleOpen;
    bool titleShown;
    readonly List<SpriteRenderer> steam = new List<SpriteRenderer>();
    readonly List<Transform> rain = new List<Transform>();
    readonly List<SpriteRenderer> petals = new List<SpriteRenderer>();
    readonly List<SpriteRenderer> snow = new List<SpriteRenderer>();
    float ambT;
    RectTransform selectRoot;
    Text[] selectLines;
    Text selectPotText;
    RectTransform canvasRect;
    Camera cam;

    public bool Busy => busy || titleOpen || (dialogue != null && dialogue.IsPlaying) || (cook != null && cook.IsOpen)
                        || (packUI != null && packUI.IsOpen) || (coldUI != null && coldUI.IsOpen)
                        || (signUI != null && signUI.IsOpen) || (finaleUI != null && finaleUI.IsOpen);

    /// <summary>开发期探针：把关键状态打一行日志，方便自动化验收。</summary>
    public string DebugState()
    {
        return "chapter=" + chapter
             + " busy=" + busy
             + " money=" + money
             + " coins=" + coins
             + " staff=" + (hasWaiter ? 1 : 0) + (hasHostess ? 1 : 0) + (hasChef ? 1 : 0) + (hasPacker ? 1 : 0)
             + " customers=" + customers.Count
             + " tables=" + tablesDone
             + " parties=" + partiesDone + "/" + parties.Count
             + " basket=" + basket.Count
             + " pantry=" + PantryTotal()
             + " dish=" + (carrying != null ? carrying.name : "")
             + " hasDish=" + HasDish
             + " dine=" + dinePass.Count + " deli=" + deliveryPass.Count
             + " served=" + served
             + " cell=" + player.cell
             + " facing=" + player.facing
             + " dialogue=" + (dialogue != null && dialogue.IsPlaying)
             + " cook=" + (cook != null && cook.IsOpen)
             + " amb=" + Audio.AmbienceDebug;
    }

    // =====================================================================

    void Awake()
    {
        I = this;
        TextOverrides.Init();
        Application.targetFrameRate = 60;
        Audio.Init(this);

        UIKit.Font = Resources.Load<Font>("fonts/fusion10");
        if (UIKit.Font == null) UIKit.Font = Resources.Load<Font>("fonts/simhei");
        if (UIKit.Font == null)
            Debug.LogError("[食光] 找不到字体：Assets/Resources/fonts/fusion10.ttf");

        spVeg = Art.Get("item_veg", SpriteFactory.Veggie);
        spNoodle = Art.Get("item_noodle", SpriteFactory.Noodle);
        spOnion = Art.Get("item_onion", SpriteFactory.Onion);
        spEgg = Art.Get("item_egg", SpriteFactory.Egg);
        spMeat = Art.Get("item_meat", SpriteFactory.Meat);
        spBean = Art.Get("item_bean", SpriteFactory.Sprout);
        spChili = Art.Get("item_chili", SpriteFactory.Chili);
        spBeef = Art.Get("item_beef", SpriteFactory.Beef);

        SetupCamera();
        SetupEventSystem();
        SetupCanvas();
        canvasRect = (RectTransform)canvas.transform;
        BuildTint();
        BuildHud();
        BuildOrderHud();
        BuildDialogueAndCook();
        BuildSelect();
        BuildBlur();
        BuildCards();
        BuildTitle();
        BuildFade();
        BuildFinale();

        worldRoot = new GameObject("World").transform;
        worldRoot.SetParent(transform, false);

        customerRoot = new GameObject("Customers").transform;
        customerRoot.SetParent(transform, false);

        var pgo = new GameObject("Player");
        pgo.transform.SetParent(transform, false);
        player = pgo.AddComponent<PlayerController>();
        player.Init(this, new Vector2Int(10, 5));

        marker = new GameObject("Marker").AddComponent<SpriteRenderer>();
        marker.sprite = Art.Get("fx_marker", SpriteFactory.Marker);
        marker.sortingOrder = 900;
        marker.transform.SetParent(transform, false);
        marker.gameObject.SetActive(false);

        BuildRoom(Room.Dining, new Vector2Int(10, 5));
        RefreshHud();

#if UNITY_EDITOR
        gameObject.AddComponent<DshGrab>();
#endif
    }

    IEnumerator Start()
    {
        yield return new WaitForSeconds(0.2f);
        yield return StartCoroutine(Fade(0f, 0.6f));

        if (!titleShown)
        {
            titleOpen = true;
            titleRoot.gameObject.SetActive(true);

            while (titleOpen) yield return null;

            titleRoot.gameObject.SetActive(false);
            titleShown = true;
        }

        yield return StartCoroutine(dialogue.Play(Lines.Intro));
        Toast("方向键走。巷口摊位前按 E 买。");
    }

    // =====================================================================
    //  每帧
    // =====================================================================

    void Update()
    {
        if (titleOpen)
        {
            if (titleHint != null)
            {
                var c = titleHint.color;
                c.a = 0.5f + Mathf.Sin(Time.time * 2.6f) * 0.34f;
                titleHint.color = c;
            }

            if (Input.anyKeyDown) titleOpen = false;
        }

        UpdateAmbient();
        UpdateLabels();
        TextOverrides.Tick();
        UpdateCarry();
        UpdatePatience();

        // 客人越多，馆子里越吵
        if (room == Room.Dining && !storyDone)
            Audio.SetAmbienceVolume(0.10f + Mathf.Min(customers.Count, 4) * 0.055f);

        if (Input.GetKeyDown(KeyCode.R))
        {
            Restart();
            return;
        }

        // F8：改了 text_overrides.json 后热重载
        if (Input.GetKeyDown(KeyCode.F8))
        {
            TextOverrides.Reload();
            Toast("文本已重新加载");
        }

        // ---- 测试用，不写进任何说明 ----
        // F9 跳章；F10 加钱；F11 第四章满桌；F12 第四章直接回结尾
        if (!titleOpen)
        {
            // F9：先跳第二章，再按一次跳第三章
            if (Input.GetKeyDown(KeyCode.F9))
            {
                if (chapter == 1) { DebugJumpChapter2(); return; }
                if (chapter == 2) { DebugJumpChapter3(); return; }
                if (chapter == 3) { DebugJumpChapter4(); return; }
            }

            if (Input.GetKeyDown(KeyCode.F10))
            {
                if (chapter == 4)
                {
                    money += 30;
                    Toast("调试：现金 +30");
                }
                else
                {
                    coins += 30;
                    Toast("调试：罐子 +30");
                }

                RefreshHud();
            }

            // F11：第四章直接算满桌数，方便验收打烊流程
            if (Input.GetKeyDown(KeyCode.F11) && chapter == 4 && !storyDone)
            {
                tablesDone = Chapter4.GoalTables;
                partiesDone = Chapter4.GoalParties;
                RefreshHud();
                Toast("调试：桌数已满");
            }

            // F12：第四章从开头直接跳到打烊结局
            if (Input.GetKeyDown(KeyCode.F12) && chapter == 4 && !storyDone)
            {
                DebugStartChapter4Ending();
                return;
            }
        }

        UpdateOrders();
        RefreshOrderHud();

        // 第四章桌数够了，提示可以打烊
        if (chapter == 4 && !storyDone && !goalAnnounced && Chapter4GoalMet)
        {
            goalAnnounced = true;
            RefreshHud();
            Toast(Chapter4.CloseReady);
        }

        if (!Busy)
        {
            UpdateCustomers();
            UpdateHelpers();
        }

        if (Busy)
        {
            if (marker != null) marker.gameObject.SetActive(false);
            if (promptText != null) promptText.text = "";
            return;
        }

        Vector2Int target = player.cell + player.facing;
        char ch = CharAt(target);
        Goods goods = Lines.FindGoods(ch);
        bool can = goods != null || ch == 'S' || ch == 'T' || ch == 'F' || ch == 'B' || ch == 'P'
                   || ch == 'Q' || ch == 'L' || ch == 'R' || ch == 'G';
        bool atPiggy = chapter != 4 && room == Room.Kitchen && target == PiggyCell;

        if (marker != null)
        {
            marker.gameObject.SetActive(can || atPiggy);
            if (can || atPiggy) marker.transform.position = CellToWorld(target) + new Vector3(0f, 0.62f, 0f);
        }

        promptText.text = atPiggy ? PiggyPrompt() : (can ? PromptFor(ch, goods) : "");

        // 请人回柜台办，跟存钱罐分开
        if (can && ch == 'F')
        {
            if (chapter == 2)
            {
                if (!hasWaiter && Input.GetKeyDown(KeyCode.Alpha1)) HireWaiter();
                if (!hasHostess && Input.GetKeyDown(KeyCode.Alpha2)) HireHostess();
            }
            else if (chapter == 3)
            {
                if (!hasChef && Input.GetKeyDown(KeyCode.Alpha3)) HireChef();
                if (!hasPacker && Input.GetKeyDown(KeyCode.Alpha4)) HirePacker();
            }
        }

        if (atPiggy && Input.GetKeyDown(KeyCode.E)) { InteractPiggy(); return; }
        if (can && Input.GetKeyDown(KeyCode.E)) Interact(ch, goods, target);
    }

    string PiggyPrompt()
    {
        string s = coins >= Goal
            ? (chapter == 1 ? "E    砸开存钱罐" : "E    请装修队")
            : money > 0 ? "E    把 " + money + " 元存进罐子" : "E    摇摇罐子";

        return s;
    }

    void InteractPiggy()
    {
        if (coins >= Goal)
        {
            if (chapter == 1) StartCoroutine(SmashFlow());
            else StartCoroutine(RenovationFlow());
            return;
        }

        if (money > 0) { DepositMoney(); return; }

        StartCoroutine(dialogue.Play(Lines.PiggyIdle));
    }

    string PromptFor(char ch, Goods goods)
    {
        if (goods != null)
        {
            if (goods.item == 'n' && money < goods.price && !HasIngredient('n'))
                return "E    赊一把面　" + goods.price + " 元";
            return "E    买" + goods.name + "　" + goods.price + " 元";
        }

        switch (ch)
        {
            case 'S': return "E    生火做饭";
            case 'T': return "E    上菜";
            case 'B': return "E    看配方";
            case 'P':
                if (carrying != null) return "E    放在堂食台";
                if (dinePass.Count == 0) return "堂食台空着";
                return "E    端一碗（台上 " + dinePass.Count + " 份）";
            case 'G':
                if (basket.Count > 0)
                    return "E    把食材存进柜子（柜里 " + PantryTotal() + " 份）";
                return "E    看看食材柜（" + PantryTotal() + " 份）";
            case 'Q':
                if (carrying != null) return "E    放在外卖台";
                if (deliveryPass.Exists(b => !b.packed)) return "E    打包";
                if (deliveryPass.Count > 0) return "外卖台上都是打包好的";
                return "外卖台空着";
            case 'L':
                return "E    做冷盘";
            case 'R':
                return ice > 0 ? "E    取一块冰（还有 " + ice + " 块）" : "冰箱里还没结冰";
            case 'F':
                if (chapter == 4)
                {
                    if (Chapter4GoalMet) return "E    翻牌子，打烊";
                    return "E    看账台　" + Chapter4.TableLabel(tablesDone, partiesDone);
                }
                if (chapter == 3)
                {
                    string s = coins >= Chapter3.GoalCoins && rating >= Chapter3.GoalRating
                        ? "E    挂推荐位"
                        : money > 0 ? "E    存进手机" : "E    看手机";
                    if (!hasChef) s += "　3 大厨 " + Chapter3.ChefPrice;
                    if (!hasPacker) s += "　4 打包员 " + Chapter3.PackerPrice;
                    return s;
                }
                if (chapter == 2 && (!hasWaiter || !hasHostess))
                {
                    string s = "E    看柜台";
                    if (!hasWaiter) s += "　1 服务员 " + Chapter2.WaiterPrice;
                    if (!hasHostess) s += "　2 招待 " + Chapter2.HostessPrice;
                    return s;
                }
                return "E    看柜台";
        }
        return "";
    }

    void Interact(char ch, Goods goods, Vector2Int cell)
    {
        if (goods != null)
        {
            Buy(goods);
            return;
        }

        switch (ch)
        {
            case 'S': StartCoroutine(TryCook()); break;
            case 'T': StartCoroutine(TryServe(cell)); break;
            case 'P': UseDineTable(); break;
            case 'Q': UseDeliveryTable(); break;
            case 'G': UsePantry(); break;
            case 'L': StartCoroutine(OpenColdMenu()); break;
            case 'R': TakeIce(); break;
            case 'B': StartCoroutine(ShowRecipe()); break;
            case 'F':
                if (chapter == 4) { UseCounter4(); break; }
                if (chapter == 3) { UsePhone(); break; }
                StartCoroutine(dialogue.Play(Lines.CounterLine));
                break;
        }
    }

    /// <summary>第四章的柜台：账台兼打烊开关</summary>
    void UseCounter4()
    {
        if (storyDone) return;

        if (Chapter4GoalMet)
        {
            StartCoroutine(ClosingFlow());
            return;
        }

        Toast(Chapter4.CloseEarly + "　" + Chapter4.TableLabel(tablesDone, partiesDone));
    }

    void UsePhone()
    {
        if (coins >= Chapter3.GoalCoins && rating >= Chapter3.GoalRating)
        {
            StartCoroutine(EndFlow3());
            return;
        }

        if (money > 0) { DepositMoney(); return; }

        Toast("手机上挂着几张单，还没人接。");
    }

    // =====================================================================
    //  第一章流程
    // =====================================================================

    void Buy(Goods goods)
    {
        if (!HasItem(goods.item) && basket.Count >= Lines.BasketSize)
        {
            StartCoroutine(dialogue.Play(Lines.BasketFull));
            return;
        }

        if (money < goods.price)
        {
            // 兜底：钱花光了又没买面，面摊赊一把，绝不让人卡在这里
            if (goods.item == 'n' && !HasIngredient('n'))
            {
                AddItem('n');
                RefreshHud();
                Toast("赊了一把面，下回给");
                StartCoroutine(dialogue.Play(Lines.Credit));
                return;
            }

            StartCoroutine(dialogue.Play(Lines.NoMoney));
            return;
        }

        money -= goods.price;
        AddItem(goods.item);
        RefreshHud();
        Toast("买了「" + goods.name + "」　-" + goods.price + " 元");
        StartCoroutine(dialogue.Play(new[] { new Line(goods.vendor, goods.line) }));
    }

    bool HasItem(char item)
    {
        for (int i = 0; i < basket.Count; i++)
            if (basket[i].item == item) return true;
        return false;
    }

    void AddItem(char item)
    {
        for (int i = 0; i < basket.Count; i++)
        {
            if (basket[i].item == item)
            {
                basket[i].count++;
                return;
            }
        }

        basket.Add(new Slot { item = item, count = 1 });
    }

    void RemoveItem(char item)
    {
        for (int i = 0; i < basket.Count; i++)
        {
            if (basket[i].item != item) continue;
            basket[i].count--;
            if (basket[i].count <= 0) basket.RemoveAt(i);
            return;
        }
    }

    int PantryCountOf(char item)
    {
        int n = 0;
        foreach (var s in pantry) if (s.item == item) n += s.count;
        return n;
    }

    int TotalCountOf(char item)
    {
        int n = PantryCountOf(item);
        foreach (var s in basket) if (s.item == item) n += s.count;
        return n;
    }

    bool HasIngredient(char item) => TotalCountOf(item) > 0;

    int PantryTotal()
    {
        int n = 0;
        foreach (var s in pantry) n += s.count;
        return n;
    }

    /// <summary>先吃篮子，再吃柜子</summary>
    void ConsumeIngredient(char item)
    {
        for (int i = 0; i < basket.Count; i++)
        {
            if (basket[i].item != item) continue;
            basket[i].count--;
            if (basket[i].count <= 0) basket.RemoveAt(i);
            return;
        }

        for (int i = 0; i < pantry.Count; i++)
        {
            if (pantry[i].item != item) continue;
            pantry[i].count--;
            if (pantry[i].count <= 0) pantry.RemoveAt(i);
            return;
        }
    }

    /// <summary>锅边能用的料：篮子 + 柜子，按固定顺序合并</summary>
    List<Slot> AvailableIngredients()
    {
        var list = new List<Slot>();
        foreach (var item in IngredientOrder)
        {
            int n = TotalCountOf(item);
            if (n > 0) list.Add(new Slot { item = item, count = n });
        }
        return list;
    }

    List<char> AllIngredientChars()
    {
        var list = new List<char>();
        foreach (var item in IngredientOrder)
            if (TotalCountOf(item) > 0) list.Add(item);
        return list;
    }

    bool HasAnyIngredient() => AllIngredientChars().Count > 0;

    /// <summary>存进柜子，返回实际存了多少份</summary>
    int StoreInPantry(char item, int count)
    {
        if (count <= 0) return 0;

        foreach (var slot in pantry)
        {
            if (slot.item != item) continue;
            int room = PantryMax - slot.count;
            int n = Mathf.Min(room, count);
            slot.count += n;
            return n;
        }

        if (pantry.Count >= PantryTypes) return 0;

        int add = Mathf.Min(PantryMax, count);
        pantry.Add(new Slot { item = item, count = add });
        return add;
    }

    void ReturnIngredient(char item)
    {
        // 优先放回篮子；篮子塞不下就回柜子
        if (HasItem(item) || basket.Count < Lines.BasketSize)
        {
            AddItem(item);
            return;
        }

        StoreInPantry(item, 1);
    }

    string PantrySummary()
    {
        if (pantry.Count == 0) return "食材柜空着。";

        int total = 0;
        string s = "柜里：";
        int shown = 0;

        foreach (var slot in pantry)
        {
            total += slot.count;
            if (shown < 4)
            {
                if (shown > 0) s += "　";
                s += Lines.NameOf(slot.item) + " ×" + slot.count;
                shown++;
            }
        }

        if (pantry.Count > 4) s += "　…";
        return s + "　共 " + total + " 份";
    }

    void TakeIce()
    {
        if (ice <= 0) { Toast("冰箱里还没结冰。"); return; }
        ice--;
        RefreshHud();
        Toast("取了一块冰");
    }

    IEnumerator OpenColdMenu()
    {
        if (carrying != null) { Toast("手上还端着一碗，先放下。"); yield break; }

        int pick = -1;
        yield return StartCoroutine(coldUI.Play(
            i => Chapter3.ColdDishes[i].CanMake(AllIngredientChars(), ice),
            r => pick = r));

        if (pick < 0 || pick >= Chapter3.ColdDishes.Length) yield break;

        var def = Chapter3.ColdDishes[pick];
        if (!def.CanMake(AllIngredientChars(), ice)) { Toast("料不够了。"); yield break; }

        busy = true;

        foreach (var need in def.items)
        {
            if (need == 'i') ice--;
            else ConsumeIngredient(need);
        }

        RefreshHud();
        yield return new WaitForSeconds(def.seconds);

        AddToHand(def.name, 2, def.price, true);
        busy = false;
    }

    IEnumerator TryCook()
    {
        if (!HasAnyIngredient())
        {
            yield return StartCoroutine(dialogue.Play(Lines.StoveLocked));
            yield break;
        }

        if (carrying != null)
        {
            Toast("手上还端着一碗。先放下。");
            yield break;
        }

        var pot = new List<char>();
        var available = AvailableIngredients();

        busy = true;
        selectRoot.gameObject.SetActive(true);
        bool confirm = false;

        while (!confirm)
        {
            DrawSelect(pot, available);

            for (int i = 0; i < available.Count && i < selectLines.Length; i++)
            {
                bool pressed = i < 9
                    ? Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + i))
                    : Input.GetKeyDown(KeyCode.Alpha0);

                if (!pressed) continue;
                if (available[i].count <= 0 || pot.Count >= 4) continue;

                pot.Add(available[i].item);
                available[i].count--;
                ConsumeIngredient(available[i].item);
            }

            if (Input.GetKeyDown(KeyCode.Backspace) && pot.Count > 0)
            {
                char last = pot[pot.Count - 1];
                pot.RemoveAt(pot.Count - 1);
                ReturnIngredient(last);
                available = AvailableIngredients();
            }

            if (pot.Count > 0 && Input.GetKeyDown(KeyCode.Space)) confirm = true;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                foreach (var c in pot) ReturnIngredient(c);
                pot.Clear();
                basket.RemoveAll(s => s.count <= 0);
                pantry.RemoveAll(s => s.count <= 0);
                selectRoot.gameObject.SetActive(false);
                RefreshHud();
                busy = false;
                yield break;
            }

            yield return null;
        }

        selectRoot.gameObject.SetActive(false);
        basket.RemoveAll(s => s.count <= 0);
        pantry.RemoveAll(s => s.count <= 0);

        string made = Lines.DishName(pot);
        if (made == null)
        {
            // 没放面 —— 把锅里的东西退回去，不扣
            foreach (var c in pot) ReturnIngredient(c);
            pot.Clear();
            basket.RemoveAll(s => s.count <= 0);
            pantry.RemoveAll(s => s.count <= 0);
            RefreshHud();
            busy = false;
            yield return StartCoroutine(dialogue.Play(Lines.StoveLocked));
            yield break;
        }

        RefreshHud();

        int hits = 0;
        yield return StartCoroutine(cook.Play(r => hits = r));

        AddToHand(made, hits, Lines.DishPrice(pot));
        busy = false;
    }

    /// <summary>做好的餐端在手上，放哪由玩家决定</summary>
    void AddToHand(string made, int hits, int price, bool cold = false)
    {
        // 冷盘没有刀工，按原价卖
        carrying = new Bowl { name = made, quality = cold ? 0 : hits, price = price, cold = cold };
        ShowCarry();
        Toast(made + " 好了　端在手上，选个台子放下");
    }

    void RefreshPass()
    {
        foreach (var go in passSprites) if (go != null) Destroy(go);
        passSprites.Clear();

        DrawTable(dinePass, 'P', false);
        DrawTable(deliveryPass, 'Q', true);
    }

    void DrawTable(List<Bowl> list, char mapChar, bool delivery)
    {
        var cells = PassCells(mapChar);

        for (int i = 0; i < list.Count && i < cells.Count; i++)
        {
            var go = new GameObject("TableItem");
            go.transform.SetParent(worldRoot, false);
            go.transform.position = CellToWorld(cells[i]) + new Vector3(0f, 0.30f, 0f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = delivery && list[i].packed
                ? Art.Get("obj_bag", SpriteFactory.Bag)
                : Art.Get("obj_bowl", SpriteFactory.Bowl);
            sr.sortingOrder = SortOrder(cells[i]) + 4;
            passSprites.Add(go);
        }
    }

    List<Vector2Int> PassCells(char mapChar)
    {
        var list = new List<Vector2Int>();
        for (int r = 0; r < grid.Length; r++)
            for (int x = 0; x < grid[r].Length; x++)
                if (grid[r][x] == mapChar) list.Add(new Vector2Int(x, ROWS - 1 - r));

        list.Sort((a, b) => a.x.CompareTo(b.x));
        return list;
    }

    void ShowCarry()
    {
        if (carrySprite != null) Destroy(carrySprite);
        if (carrying == null) return;

        carrySprite = new GameObject("Carry");
        carrySprite.transform.SetParent(worldRoot, false);

        var sr = carrySprite.AddComponent<SpriteRenderer>();
        sr.sprite = Art.Get("obj_bowl", SpriteFactory.Bowl);
        sr.sortingOrder = 400;
    }

    /// <summary>堂食台：手里有就放下，没有就端一碗</summary>
    void UseDineTable()
    {
        if (carrying != null)
        {
            if (dinePass.Count >= PassSlots) { Toast("堂食台放满了。"); return; }
            dinePass.Add(carrying);
            carrying = null;
            ShowCarry();
            RefreshPass();
            Toast("放在堂食台");
            return;
        }

        if (dinePass.Count == 0) { Toast("堂食台空着。"); return; }

        carrying = dinePass[0];
        dinePass.RemoveAt(0);
        RefreshPass();
        ShowCarry();
        Toast("端起「" + carrying.name + "」");
    }

    /// <summary>食材柜：把篮子里的料一次存进去，做菜时直接从柜里取</summary>
    void UsePantry()
    {
        if (basket.Count == 0)
        {
            Toast(PantrySummary());
            return;
        }

        int moved = 0;
        string detail = "";
        var copy = new List<Slot>(basket);

        foreach (var slot in copy)
        {
            int n = StoreInPantry(slot.item, slot.count);
            if (n <= 0) continue;

            slot.count -= n;
            moved += n;
            detail += Lines.NameOf(slot.item) + " ×" + n + "　";
        }

        basket.RemoveAll(s => s.count <= 0);
        RefreshHud();

        if (moved > 0)
            Toast("存进食材柜　" + detail + (basket.Count > 0 ? "（柜子放不下了）" : ""));
        else
            Toast("食材柜放不下了。");
    }

    /// <summary>外卖台：放碗、打包、或者什么都不做</summary>
    void UseDeliveryTable()
    {
        if (carrying != null)
        {
            if (deliveryPass.Count >= PassSlots) { Toast("外卖台放满了。"); return; }

            carrying.packed = false;
            deliveryPass.Add(carrying);
            carrying = null;
            ShowCarry();
            RefreshPass();
            Toast("放在外卖台　等打包");
            return;
        }

        int idx = deliveryPass.FindIndex(b => !b.packed);
        if (idx < 0)
        {
            Toast(deliveryPass.Count > 0 ? "台上的都打好包了。" : "外卖台空着。");
            return;
        }

        StartCoroutine(PackFlow(idx));
    }

    IEnumerator PackFlow(int idx)
    {
        if (idx < 0 || idx >= deliveryPass.Count) yield break;

        busy = true;
        int hits = 0;
        yield return StartCoroutine(packUI.Play(r => hits = r));
        busy = false;

        if (idx >= deliveryPass.Count) yield break;

        var b = deliveryPass[idx];
        b.packed = true;
        if (hits < 3) b.price = Mathf.RoundToInt(b.price * (hits == 2 ? 0.85f : 0.7f));

        RefreshPass();
        Toast(hits == 3 ? "封得严实" : hits == 2 ? "有点洒，少收了点" : "洒汤了");
    }

    void UpdateCarry()
    {
        if (carrySprite == null || player == null) return;
        carrySprite.transform.position = CellToWorld(player.cell) + new Vector3(0f, 0.55f, 0f);
    }

    void BuildSelect()
    {
        selectRoot = UIKit.Full(canvas.transform, new Color(0.05f, 0.04f, 0.04f, 0.88f));

        var title = UIKit.Label(selectRoot, "往锅里放", 24, new Color(0.95f, 0.84f, 0.66f), TextAnchor.MiddleCenter);
        UIKit.Pin(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(600, 40), new Vector2(0, 212));

        selectPotText = UIKit.Label(selectRoot, "", 20, new Color(0.98f, 0.9f, 0.7f), TextAnchor.MiddleCenter);
        UIKit.Pin(selectPotText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(820, 32), new Vector2(0, 168));

        selectLines = new Text[CookSlots];
        for (int i = 0; i < CookSlots; i++)
        {
            selectLines[i] = UIKit.Label(selectRoot, "", 20, Color.white, TextAnchor.MiddleLeft);
            UIKit.Pin(selectLines[i].rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(460, 30), new Vector2(0, 120 - i * 32));
        }

        var hint = UIKit.Label(selectRoot, "1-9 / 0 放一份　退格 拿回来　空格 下锅　Esc 算了", 16, new Color(1f, 1f, 1f, 0.6f), TextAnchor.MiddleCenter);
        UIKit.Pin(hint.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(900, 30), new Vector2(0, -214));

        selectRoot.gameObject.SetActive(false);
    }

    void DrawSelect(List<char> pot, List<Slot> available)
    {
        if (selectPotText != null)
        {
            string s = pot.Count == 0 ? "锅　空" : "锅　";
            foreach (var c in pot) s += Lines.NameOf(c) + "　";
            selectPotText.text = s + "（" + pot.Count + " / 4）";
        }

        for (int i = 0; i < selectLines.Length; i++)
        {
            if (selectLines[i] == null) continue;

            if (i < available.Count)
            {
                var slot = available[i];
                string key = i == 9 ? "0" : (i + 1).ToString();
                selectLines[i].text = key + "　" + Lines.NameOf(slot.item) + "　×" + slot.count;
                selectLines[i].color = slot.count > 0 ? Color.white : new Color(1f, 1f, 1f, 0.28f);
            }
            else
            {
                selectLines[i].text = "";
            }
        }
    }

    IEnumerator ShowRecipe()
    {
        captionText.fontSize = 20;
        captionText.alignment = TextAnchor.MiddleLeft;

        yield return StartCoroutine(ShowCard(false, chapter == 1 ? Lines.RecipeText1 : Lines.RecipeText, Lines.RecipeCite, 6f));

        captionText.fontSize = 26;
        captionText.alignment = TextAnchor.MiddleCenter;
    }

    // =====================================================================
    //  第二章：请的人
    // =====================================================================

    // ---------- 帮手实体 ----------

    class Helper
    {
        public string kind;                 // waiter / hostess
        public GameObject go;
        public SpriteRenderer sr;
        public Vector2Int cell;
        public Vector2Int home;
        public List<Vector2Int> path;
        public int pathIndex;
        public string phase = "idle";       // idle / toTarget / work / home
        public Customer target;
        public Bowl bowl;
        public float workTimer;
        public float cooldown;
        public Text label;
    }

    static string HelperName(string kind)
    {
        switch (kind)
        {
            case "waiter": return "服务员";
            case "hostess": return "招待";
            case "chef": return "大厨";
            case "packer": return "打包员";
            case "rider": return "骑手";
        }
        return "";
    }

    Helper waiter;
    Helper hostess;
    Helper chef;
    Helper packer;
    Helper rider;

    void SpawnHelpers()
    {
        // 旧的名字牌要一起清掉
        foreach (var h in new[] { waiter, hostess, chef, packer, rider })
            if (h != null && h.label != null) Destroy(h.label.gameObject);

        waiter = null;
        hostess = null;
        chef = null;
        packer = null;
        rider = null;

        if (storyDone) return;

        bool diningCrew = chapter >= 2;
        bool kitchenCrew = chapter == 3 || chapter == 4;

        if (diningCrew && room == Room.Dining)
        {
            if (hasWaiter)
                waiter = CreateHelper("waiter", new Vector2Int(8, 1), SpriteFactory.Vendor2, new Color(0.92f, 0.95f, 1f));

            if (hasHostess)
                hostess = CreateHelper("hostess", new Vector2Int(12, 2), SpriteFactory.Npc, new Color(1f, 0.86f, 0.84f));
        }

        if (kitchenCrew && room == Room.Kitchen)
        {
            if (hasChef)
                chef = CreateHelper("chef", new Vector2Int(4, 8), SpriteFactory.Vendor, new Color(1f, 0.94f, 0.86f));

            if (hasPacker)
                packer = CreateHelper("packer", new Vector2Int(10, 5), SpriteFactory.Vendor2, new Color(0.92f, 1f, 0.94f));

            // 骑手只有一位，但每次进店随机是黄衣还是蓝衣
            bool yellow = Random.Range(0, 2) == 0;
            rider = CreateHelper("rider", new Vector2Int(6, 1),
                yellow ? (System.Func<Sprite>)SpriteFactory.Vendor : SpriteFactory.Npc,
                yellow ? new Color(1f, 0.88f, 0.34f) : new Color(0.52f, 0.72f, 1f));

            if (rider != null && rider.go != null)
            {
                var cap = new GameObject("cap");
                cap.transform.SetParent(rider.go.transform, false);
                cap.transform.localPosition = new Vector3(0f, 0.34f, 0f);
                var csr = cap.AddComponent<SpriteRenderer>();
                csr.sprite = SpriteFactory.Cap();
                csr.color = yellow ? new Color(0.96f, 0.80f, 0.24f) : new Color(0.36f, 0.58f, 0.95f);
                csr.sortingOrder = 410;
            }
        }
    }

    Helper CreateHelper(string kind, Vector2Int home, System.Func<Sprite> body, Color tint)
    {
        var go = new GameObject("Helper_" + kind);
        go.transform.SetParent(worldRoot, false);
        go.transform.position = CellToWorld(home);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = body();
        sr.color = tint;
        sr.sortingOrder = SortOrder(home) + 5;

        var label = UIKit.Label(canvas.transform, HelperName(kind), 18, new Color(0.96f, 0.90f, 0.74f, 0.85f), TextAnchor.MiddleCenter);
        label.rectTransform.sizeDelta = new Vector2(120, 20);

        return new Helper { kind = kind, go = go, sr = sr, cell = home, home = home, label = label };
    }

    void UpdateHelpers()
    {
        if (storyDone) return;

        bool diningCrew = chapter >= 2;
        bool kitchenCrew = chapter == 3 || chapter == 4;

        if (diningCrew && room == Room.Dining)
        {
            UpdateHelper(waiter, Time.deltaTime);
            UpdateHelper(hostess, Time.deltaTime);
        }

        if (kitchenCrew && room == Room.Kitchen)
        {
            UpdateHelper(chef, Time.deltaTime);
            UpdateHelper(packer, Time.deltaTime);
            UpdateHelper(rider, Time.deltaTime);
        }
    }

    void UpdateOrders()
    {
        if ((chapter != 3 && chapter != 4) || storyDone) return;

        if (ice < 4)
        {
            iceTimer += Time.deltaTime;
            if (iceTimer >= 7f) { iceTimer = 0f; ice++; RefreshHud(); }
        }

        if (rating < 4.6f) rating = Mathf.Min(4.6f, rating + Time.deltaTime * 0.002f);

        orderTimer -= Time.deltaTime;
        if (orderTimer <= 0f && orders.Count < 2)
        {
            orderTimer = Random.Range(26f, 36f);
            string d = WantPool[Random.Range(0, WantPool.Length)];
            int pay = Mathf.CeilToInt(Lines.DishPriceOf(d) * 1.5f);
            orders.Add(new Order { dish = d, pay = pay, left = OrderLimit });
            Toast("外卖单　" + d + "　" + pay + " 元");
            Audio.Sfx("sfx_type", 0.5f);
        }

        for (int i = orders.Count - 1; i >= 0; i--)
        {
            orders[i].left -= Time.deltaTime;
            if (orders[i].left <= 0f)
            {
                string lost = orders[i].dish;
                orders.RemoveAt(i);
                rating = Mathf.Max(3.4f, rating - 0.05f);
                Toast("超时了　「" + lost + "」　评分 " + rating.ToString("0.0"));
            }
        }
    }

    void UpdateHelper(Helper h, float dt)
    {
        if (h == null || h.go == null) return;

        if (h.phase == "idle")
        {
            if (h.cooldown > 0f) { h.cooldown -= dt; return; }

            switch (h.kind)
            {
                case "waiter": TryWaiterTask(h); break;
                case "chef": TryChefTask(h); break;
                case "packer": TryPackerTask(h); break;
                case "rider": TryRiderTask(h); break;
                default: TryHostessTask(h); break;
            }
            return;
        }

        if (h.phase == "work")
        {
            h.workTimer -= dt;
            if (h.workTimer <= 0f) FinishHelperWork(h);
            return;
        }

        // 走路：朝当前格移动，到了再取下一格
        Vector3 goal = CellToWorld(h.cell);
        h.go.transform.position = Vector3.MoveTowards(h.go.transform.position, goal, 3.4f * dt);

        if ((h.go.transform.position - goal).sqrMagnitude < 0.0025f)
        {
            if (h.pathIndex < h.path.Count)
            {
                h.cell = h.path[h.pathIndex++];
                h.sr.sortingOrder = SortOrder(h.cell) + 5;
            }
            else if (h.phase == "toTarget")
            {
                h.phase = "work";
                h.workTimer = h.kind == "waiter" ? 1.2f : 2.0f;
            }
            else if (h.phase == "home")
            {
                h.phase = "idle";
                h.go.transform.position = CellToWorld(h.home);
            }
        }
    }

    // ---------- 第三章的三个帮手 ----------

    void TryChefTask(Helper h)
    {
        if (orders.Count == 0) return;

        char ing = '\0';
        foreach (var item in IngredientOrder)
        {
            if (item != 'n' && TotalCountOf(item) > 0) { ing = item; break; }
        }
        if (ing == '\0') { h.cooldown = 2.5f; return; }

        ConsumeIngredient(ing);
        RefreshHud();

        h.target = null;
        h.phase = "work";
        h.workTimer = Random.Range(7.5f, 9.5f);
        Toast("大厨开火　用掉一份" + Lines.NameOf(ing));
    }

    void TryPackerTask(Helper h)
    {
        int idx = deliveryPass.FindIndex(b => !b.packed);
        if (idx < 0) { h.cooldown = 1.5f; return; }

        h.phase = "work";
        h.workTimer = 2.4f;
    }

    void TryRiderTask(Helper h)
    {
        int idx = deliveryPass.FindIndex(b => b.packed);
        if (idx < 0 || orders.Count == 0) { h.cooldown = 1.5f; return; }

        h.phase = "work";
        h.workTimer = 1.4f;
    }

    void TryWaiterTask(Helper h)
    {
        if (dinePass.Count == 0) return;

        for (int i = 0; i < dinePass.Count; i++)
        {
            Bowl b = dinePass[i];
            Customer c = customers.Find(k => k.seated && k.want == b.name);
            if (c == null) continue;

            Vector2Int? stand = ApproachTo(c.seat);
            if (stand == null) continue;

            var path = FindNpcPath(h.cell, stand.Value);
            if (path == null) { h.cooldown = 2.5f; return; }

            // 端起碗再走
            h.bowl = b;
            dinePass.RemoveAt(i);
            RefreshPass();

            h.target = c;
            StartHelperPath(h, path, "toTarget");
            return;
        }
    }

    void TryHostessTask(Helper h)
    {
        Customer worst = null;
        foreach (var c in customers)
        {
            if (!c.seated) continue;
            if (c.patience / c.patienceMax > 0.7f) continue;
            if (worst == null || c.patience < worst.patience) worst = c;
        }

        if (worst == null) return;

        Vector2Int? stand = ApproachTo(worst.seat);
        if (stand == null) return;

        var path = FindNpcPath(h.cell, stand.Value);
        if (path == null) { h.cooldown = 2.5f; return; }

        h.target = worst;
        StartHelperPath(h, path, "toTarget");
    }

    void StartHelperPath(Helper h, List<Vector2Int> path, string phase)
    {
        h.path = path;
        h.pathIndex = 0;
        h.phase = phase;

        if (path.Count > 0) { h.cell = path[0]; h.pathIndex = 1; }
        else if (phase == "toTarget") { h.phase = "work"; h.workTimer = 1.2f; }
    }

    void FinishHelperWork(Helper h)
    {
        if (h.kind == "chef")
        {
            // 大厨做完，直接放到外卖台
            string d = orders.Count > 0 ? orders[0].dish : "光面";
            deliveryPass.Add(new Bowl
            {
                name = d,
                quality = Random.Range(1, 4),
                price = Lines.DishPriceOf(d),
                packed = false
            });
            RefreshPass();
            Toast("大厨做好一份「" + d + "」　放在外卖台");
            h.cooldown = 2f;
            return;
        }

        if (h.kind == "packer")
        {
            int idx = deliveryPass.FindIndex(b => !b.packed);
            if (idx >= 0)
            {
                deliveryPass[idx].packed = true;
                RefreshPass();
                Toast("打包员封好一份");
            }
            h.cooldown = 1f;
            return;
        }

        if (h.kind == "rider")
        {
            int idx = deliveryPass.FindIndex(b => b.packed);
            if (idx >= 0 && orders.Count > 0)
            {
                var bag = deliveryPass[idx];
                int pay = orders[0].pay;
                string d = orders[0].dish;
                deliveryPass.RemoveAt(idx);
                orders.RemoveAt(0);
                RefreshPass();

                money += pay;
                rating = Mathf.Min(5f, rating + 0.03f);
                RefreshHud();
                Audio.Sfx("sfx_coin", 0.6f);
                Toast("骑手取走「" + d + "」　＋" + pay + " 元　评分 " + rating.ToString("0.0"));
            }
            h.cooldown = 1.5f;
            return;
        }

        if (h.kind == "waiter" && h.bowl != null && h.target != null && customers.Contains(h.target))
        {
            Customer c = h.target;
            int pay = h.bowl.price + h.bowl.quality * Lines.PayPerCut + (c.regular ? Lines.PayRegularBonus : 0);
            money += pay;
            Audio.Sfx("sfx_coin", 0.7f);

            PlaceBowl(BowlCellFor(c.seat));
            SettleCustomer(c, pay, true);
            RemoveCustomer(c);
            RefreshHud();

            string partyTail = c.party != null && parties.Contains(c.party)
                ? "　合桌还差 " + c.party.remaining + " 碗"
                : "";

            Toast("服务员端走了「" + h.bowl.name + "」　＋" + pay + " 元" + partyTail);
            h.bowl = null;
            h.target = null;
            h.cooldown = 6f;
        }
        else if (h.kind == "hostess" && h.target != null && customers.Contains(h.target))
        {
            Customer c = h.target;
            c.patience = Mathf.Min(c.patienceMax, c.patience + 16f);
            StartCoroutine(PatiencePop(c));
            Toast("招待过去说了两句　" + c.want + " 那桌又坐住了");
            h.target = null;
            h.cooldown = 9f;
        }
        else
        {
            h.bowl = null;
            h.target = null;
            h.cooldown = 3f;
        }

        var back = FindNpcPath(h.cell, h.home);
        if (back != null) StartHelperPath(h, back, "home");
        else h.phase = "idle";
    }

    Vector2Int? ApproachTo(Vector2Int seat)
    {
        Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        foreach (var d in dirs)
        {
            Vector2Int c = seat + d;
            if (!IsSolid(c)) return c;
        }
        return null;
    }

    List<Vector2Int> FindNpcPath(Vector2Int from, Vector2Int to)
    {
        if (from == to) return new List<Vector2Int>();

        var prev = new Dictionary<Vector2Int, Vector2Int>();
        var q = new Queue<Vector2Int>();
        prev[from] = from;
        q.Enqueue(from);

        Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        while (q.Count > 0)
        {
            var cur = q.Dequeue();
            if (cur == to) break;

            foreach (var d in dirs)
            {
                var n = cur + d;
                if (prev.ContainsKey(n)) continue;
                if (IsSolid(n)) continue;
                prev[n] = cur;
                q.Enqueue(n);
            }
        }

        if (!prev.ContainsKey(to)) return null;

        var path = new List<Vector2Int>();
        var step = to;
        while (step != from)
        {
            path.Add(step);
            step = prev[step];
        }
        path.Reverse();
        return path;
    }

    void HireWaiter()
    {
        if (hasWaiter) return;

        if (coins < Chapter2.WaiterPrice)
        {
            StartCoroutine(dialogue.Play(Chapter2.NoCoinToHire));
            return;
        }

        coins -= Chapter2.WaiterPrice;
        hasWaiter = true;
        RefreshHud();
        Audio.Sfx("sfx_coin", 0.8f);
        StartCoroutine(dialogue.Play(Chapter2.HireWaiter));
        SpawnHelpers();
    }

    void HireChef()
    {
        if (hasChef) return;
        if (coins < Chapter3.ChefPrice) { Toast("钱不够。"); return; }

        coins -= Chapter3.ChefPrice;
        hasChef = true;
        RefreshHud();
        Audio.Sfx("sfx_coin", 0.8f);
        StartCoroutine(dialogue.Play(Chapter3.HireChef));
        SpawnHelpers();
    }

    void HirePacker()
    {
        if (hasPacker) return;
        if (coins < Chapter3.PackerPrice) { Toast("钱不够。"); return; }

        coins -= Chapter3.PackerPrice;
        hasPacker = true;
        RefreshHud();
        Audio.Sfx("sfx_coin", 0.8f);
        StartCoroutine(dialogue.Play(Chapter3.HirePacker));
        SpawnHelpers();
    }

    void HireHostess()
    {
        if (hasHostess) return;

        if (coins < Chapter2.HostessPrice)
        {
            StartCoroutine(dialogue.Play(Chapter2.NoCoinToHire));
            return;
        }

        coins -= Chapter2.HostessPrice;
        hasHostess = true;
        RefreshHud();
        Audio.Sfx("sfx_coin", 0.8f);
        StartCoroutine(dialogue.Play(Chapter2.HireHostess));
        SpawnHelpers();
    }

    IEnumerator PatiencePop(Customer c)
    {
        var go = new GameObject("Pop");
        go.transform.SetParent(worldRoot, false);
        go.transform.position = CellToWorld(c.seat) + new Vector3(0f, 0.55f, 0f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Art.Get("fx_steam", SpriteFactory.SteamPuff);
        sr.color = new Color(0.92f, 1f, 0.88f, 0.9f);
        sr.sortingOrder = 430;

        float t = 0f;
        while (t < 1.1f && go != null)
        {
            t += Time.deltaTime;
            var col = sr.color;
            col.a = 0.9f * (1f - t / 1.1f);
            sr.color = col;
            go.transform.position += new Vector3(0f, 0.45f * Time.deltaTime, 0f);
            yield return null;
        }

        if (go != null) Destroy(go);
    }
    Vector2Int BowlCellFor(Vector2Int seat)
    {
        Vector2Int[] dirs = { Vector2Int.right, Vector2Int.up, Vector2Int.down, Vector2Int.left };
        foreach (var d in dirs)
        {
            Vector2Int c = seat + d;
            if (CharAt(c) == 'T') return c;
        }
        return seat;
    }

    void PlaceBowl(Vector2Int cell)
    {
        if (bowl != null) Destroy(bowl);

        bowl = new GameObject("Bowl");
        bowl.transform.SetParent(worldRoot, false);
        bowl.transform.position = CellToWorld(cell) + new Vector3(0f, 0.08f, 0f);

        var sr = bowl.AddComponent<SpriteRenderer>();
        sr.sprite = Art.Get("obj_bowl", SpriteFactory.Bowl);
        sr.sortingOrder = SortOrder(cell) + 3;
    }

    void DepositMoney()
    {
        int d = money;
        coins += d;
        money = 0;
        RefreshHud();

        if (coins >= Goal) Toast("存进 " + d + " 元　罐子满了。砸开它。");
        else Toast("存进 " + d + " 元　罐里 " + coins + " / " + Goal);
    }

    IEnumerator TryServe(Vector2Int cell)
    {
        if (carrying == null)
        {
            yield return StartCoroutine(dialogue.Play(Lines.TableLocked));
            yield break;
        }

        Customer c = CustomerAt(cell, carrying.name);
        if (c == null)
        {
            yield return StartCoroutine(dialogue.Play(Lines.NoCustomer));
            yield break;
        }

        busy = true;

        PlaceBowl(BowlCellFor(c.seat));

        bool right = (carrying.name == c.want);
        yield return StartCoroutine(dialogue.Play(right
            ? (c.regular ? Lines.PraiseRegular() : Lines.Praise())
            : Lines.Sorry()));

        int pay = right
            ? carrying.price + carrying.quality * Lines.PayPerCut + (c.regular ? Lines.PayRegularBonus : 0)
            : Lines.PayWrong;
        money += pay;
        Audio.Sfx("sfx_coin", right ? 0.9f : 0.4f);
        RefreshHud();

        if (bowl != null)
        {
            var bsr = bowl.GetComponent<SpriteRenderer>();
            if (bsr != null) bsr.sprite = Art.Get("obj_bowl_empty", SpriteFactory.BowlEmpty);
        }

        yield return new WaitForSeconds(0.3f);

        string servedName = carrying.name;
        int servedQ = carrying.quality;

        SettleCustomer(c, pay, right);

        RemoveCustomer(c);
        carrying = null;
        ShowCarry();
        busy = false;

        string partyTail = c.party != null && parties.Contains(c.party)
            ? "　合桌还差 " + c.party.remaining + " 碗"
            : "";

        if (right) Toast((c.regular ? "熟客　＋" : "接对了　＋") + pay + " 元　" + servedName + " · 刀工 " + servedQ + "/3" + partyTail);
        else Toast("不对口　只给了 " + pay + " 元" + partyTail);
    }

    /// <summary>第四章记账：散客算一桌，合桌算进这一桌的账上。</summary>
    void SettleCustomer(Customer c, int pay, bool right)
    {
        if (chapter != 4) return;

        if (c.party != null)
        {
            PartyMemberPaid(c.party, pay, right);
            PartyMemberLeft(c.party, true);
        }
        else
        {
            tablesDone++;
            singlesServedSinceParty++;
        }

        RefreshHud();
    }

    // =====================================================================
    //  客人
    // =====================================================================

    static readonly Vector2Int[] Seats =
    {
        new Vector2Int(8, 6), new Vector2Int(7, 8), new Vector2Int(6, 5), new Vector2Int(5, 7),
        new Vector2Int(13, 4), new Vector2Int(15, 5), new Vector2Int(14, 2), new Vector2Int(16, 3),
    };

    static readonly string[] Wants =
    {
        "光面", "葱油面", "蛋面", "青菜面", "葱油蛋面", "青菜蛋面",
    };

    // 第二章：菜单变多，开始有人点贵的
    static readonly string[] Wants2 =
    {
        "光面", "葱油面", "蛋面", "青菜面", "葱油蛋面", "青菜蛋面",
        "肉丝面", "豆芽面", "辣面",
        "青菜肉丝面", "豆芽肉丝面", "辣椒肉丝面",
        "牛肉面", "牛肉豆芽面", "红烧牛肉面",
    };

    // 第三章：天热，冷盘点得多
    static readonly string[] Wants3 =
    {
        "凉面", "青菜面", "肉丝面", "豆芽肉丝面", "牛肉面",

        "拍黄瓜", "拍黄瓜", "拍黄瓜",
        "辣拍黄瓜", "辣拍黄瓜",
        "西瓜切盘", "西瓜切盘",
        "西瓜冰沙", "西瓜冰沙",
    };

    string[] WantPool => chapter == 1 ? Wants : chapter == 2 ? Wants2 : chapter == 3 ? Wants3 : Chapter4.Menu;

    void UpdateCustomers()
    {
        if (storyDone || room != Room.Dining) return;

        // 桌数凑够了，就不再进人，等打烊
        if (chapter == 4 && Chapter4GoalMet) return;

        spawnTimer -= Time.deltaTime;
        if (spawnTimer > 0f) return;

        // 第三章评分高的时候，人来得更密；第四章要坐满八桌
        spawnTimer = chapter == 3 ? (rating >= 4.5f ? 3.6f : 4.6f)
                   : chapter == 4 ? 4.4f
                   : 5.5f;

        if (customers.Count >= (chapter == 3 ? 4 : chapter == 4 ? 6 : 3)) return;

        // 第四章：散客与合桌交替。先招待两桌散的，再来一家人坐满一整桌。
        if (chapter == 4 && parties.Count == 0 && partiesDone < Chapter4.GoalParties)
        {
            const int need = 2;

            if (singlesServedSinceParty >= need)
            {
                if (TrySpawnParty()) return;

                // 没有整桌空着，就先不进人，别把桌子拆散
                return;
            }
        }

        var free = new List<Vector2Int>();
        foreach (var s in Seats)
        {
            bool used = false;
            foreach (var c in customers) { if (c.seat == s) { used = true; break; } }
            if (!used) free.Add(s);
        }
        if (free.Count == 0) return;

        SpawnCustomer(free[Random.Range(0, free.Count)]);
    }

    bool SeatTaken(Vector2Int seat)
    {
        foreach (var c in customers) if (c.seat == seat) return true;
        return false;
    }

    /// <summary>一家人进来：整张桌子四把椅子一次坐满。</summary>
    bool TrySpawnParty()
    {
        for (int t = 0; t < TableSeats.Length; t++)
        {
            bool free = true;
            foreach (var seat in TableSeats[t])
                if (SeatTaken(seat)) { free = false; break; }

            if (!free) continue;

            var party = new Party
            {
                total = TableSeats[t].Length,
                remaining = TableSeats[t].Length,
            };
            parties.Add(party);
            singlesServedSinceParty = 0;

            for (int i = 0; i < TableSeats[t].Length; i++)
                SpawnCustomer(TableSeats[t][i], party);

            RefreshHud();
            Toast(Chapter4.PartySit + "　" + Chapter4.PartyLabel(0, party.total));

            if (!partyIntroShown)
            {
                partyIntroShown = true;
                StartCoroutine(dialogue.Play(Chapter4.PartyComeIn));
            }

            Audio.Sfx("sfx_page", 0.5f);
            return true;
        }

        return false;
    }

    /// <summary>桌上走了一个人（不管吃没吃），看看这一桌是不是空了。</summary>
    void PartyMemberLeft(Party p, bool ate)
    {
        if (p == null || !parties.Contains(p)) return;

        p.remaining--;
        if (!ate) p.anyLeft = true;

        if (p.remaining <= 0) FinishParty(p);
    }

    void FinishParty(Party p)
    {
        if (!parties.Remove(p)) return;

        if (p.anyLeft)
        {
            Toast(Chapter4.PartyBroken);
            return;
        }

        tablesDone++;
        partiesDone++;

        int bonus = p.anyWrong ? 0 : Mathf.RoundToInt(p.paid * Chapter4.PartyBonus / 100f);
        if (bonus > 0)
        {
            money += bonus;
            RefreshHud();
        }

        Audio.Sfx("sfx_coin", 0.8f);
        Toast(p.anyWrong
            ? Chapter4.PartyDone + "　有一碗不对，加成没给"
            : Chapter4.PartyDone + "　＋" + bonus + " 元");
    }

    /// <summary>合桌加成还没算完，先把这一桌的钱记上。</summary>
    void PartyMemberPaid(Party p, int pay, bool right)
    {
        if (p == null || !parties.Contains(p)) return;

        p.paid += pay;
        if (!right) p.anyWrong = true;
    }

    Sprite CustomerSprite(int color)
    {
        if (color == 0) return Art.Get("actor_npc", SpriteFactory.Npc);
        if (color == 1) return Art.Get("actor_vendor_a", SpriteFactory.Vendor);
        return Art.Get("actor_vendor_b", SpriteFactory.Vendor2);
    }

    void SpawnCustomer(Vector2Int seat, Party party = null)
    {
        int color = Random.Range(0, 3);
        bool regular = party == null && visits[color] > 0;
        if (party == null) visits[color]++;

        var c = new Customer
        {
            color = color,
            regular = regular,
            want = WantPool[Random.Range(0, WantPool.Length)],
            seat = seat,
            party = party,
        };

        // 耐心：熟客等得久一点，一桌子人等得更久
        c.patienceMax = party != null ? Chapter4.PartyPatience : regular ? 78f : 58f;
        c.patience = c.patienceMax;

        var go = new GameObject(party != null ? "PartyGuest" : "Customer");
        go.transform.SetParent(customerRoot, false);
        go.transform.position = CellToWorld(new Vector2Int(10, 1));

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = CustomerSprite(c.color);
        sr.sortingOrder = 400;
        c.go = go;

        var label = UIKit.Label(canvas.transform, (regular ? "★ " : "") + c.want, 20, new Color(1f, 0.95f, 0.82f), TextAnchor.MiddleCenter);
        label.rectTransform.sizeDelta = new Vector2(220, 22);
        c.label = label;

        // 合桌的人不各说各的，一桌只留一个声儿，屏幕上干净些
        if (party == null)
        {
            string quote = regular
                ? Lines.QuotesRegular[Random.Range(0, Lines.QuotesRegular.Length)]
                : Lines.Quotes[Random.Range(0, Lines.Quotes.Length)];

            var q = UIKit.Label(canvas.transform, quote, 20, new Color(1f, 0.93f, 0.72f), TextAnchor.MiddleCenter);
            q.rectTransform.sizeDelta = new Vector2(460, 22);
            c.quote = q;
        }

        customers.Add(c);
        BuildPatienceBar(c);
        StartCoroutine(WalkIn(c, party != null ? Random.Range(0.05f, 0.55f) : 0f));
        if (party == null) StartCoroutine(FadeQuote(c, 5f));

        if (party == null)
            Toast(regular ? "熟客来了　要「" + c.want + "」" : "来客人了　要「" + c.want + "」");
    }

    void BuildPatienceBar(Customer c)
    {
        var back = new GameObject("BarBack");
        back.transform.SetParent(customerRoot, false);
        var bsr = back.AddComponent<SpriteRenderer>();
        bsr.sprite = SpriteFactory.Bar();
        bsr.color = new Color(0.10f, 0.08f, 0.07f, 0.75f);
        bsr.sortingOrder = 420;
        bsr.transform.localScale = new Vector3(0.95f, 0.10f, 1f);
        c.barBack = back;

        var fill = new GameObject("BarFill");
        fill.transform.SetParent(customerRoot, false);
        var fsr = fill.AddComponent<SpriteRenderer>();
        fsr.sprite = SpriteFactory.Bar();
        fsr.color = new Color(0.55f, 0.82f, 0.45f, 1f);
        fsr.sortingOrder = 421;
        fsr.transform.localScale = new Vector3(0.90f, 0.07f, 1f);
        c.barFill = fill;
    }

    void UpdatePatience()
    {
        if (room != Room.Dining || storyDone) return;

        for (int i = customers.Count - 1; i >= 0; i--)
        {
            Customer c = customers[i];
            if (!c.seated) continue;

            c.patience -= Time.deltaTime;

            Vector3 p = CellToWorld(c.seat) + new Vector3(0f, 0.70f, 0f);
            if (c.barBack != null) c.barBack.transform.position = p;
            if (c.barFill != null) c.barFill.transform.position = p + new Vector3(-0.45f * (1f - c.patience / c.patienceMax), 0f, 0f);

            float k = Mathf.Clamp01(c.patience / c.patienceMax);
            if (c.barFill != null)
            {
                var sr = c.barFill.GetComponent<SpriteRenderer>();
                sr.transform.localScale = new Vector3(0.90f * k, 0.07f, 1f);
                sr.color = Color.Lerp(new Color(0.86f, 0.32f, 0.26f), new Color(0.55f, 0.82f, 0.45f), k);
            }

            if (c.patience <= 0f)
            {
                string lost = c.want;
                Party party = c.party;
                RemoveCustomer(c);
                if (party != null) PartyMemberLeft(party, false);
                RefreshHud();
                Toast("等不及了，客人走了　本来要「" + lost + "」");
                Audio.Sfx("sfx_page", 0.5f);
            }
        }
    }

    IEnumerator FadeQuote(Customer c, float hold)
    {
        yield return new WaitForSeconds(hold);
        if (c.quote == null) yield break;

        float a = 1f;
        while (a > 0f && c.quote != null)
        {
            a -= Time.deltaTime * 0.8f;
            var col = c.quote.color;
            col.a = Mathf.Clamp01(a);
            c.quote.color = col;
            yield return null;
        }

        if (c.quote != null)
        {
            Destroy(c.quote.gameObject);
            c.quote = null;
        }
    }

    IEnumerator WalkIn(Customer c, float delay = 0f)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);
        if (c.go == null) yield break;

        var path = FindPath(new Vector2Int(10, 1), c.seat);

        if (path != null)
        {
            for (int i = 1; i < path.Count; i++)
            {
                Vector3 a = CellToWorld(path[i - 1]);
                Vector3 b = CellToWorld(path[i]);
                float t = 0f;

                while (t < 0.1f)
                {
                    t += Time.deltaTime;
                    if (c.go == null) yield break;
                    c.go.transform.position = Vector3.Lerp(a, b, Mathf.Clamp01(t / 0.1f));
                    yield return null;
                }

                if (c.go == null) yield break;
                c.go.transform.position = b;
            }
        }

        c.seated = true;
        if (c.go != null)
        {
            var sr = c.go.GetComponent<SpriteRenderer>();
            if (sr != null) sr.sortingOrder = SortOrder(c.seat) + 1;
        }
    }

    List<Vector2Int> FindPath(Vector2Int from, Vector2Int to)
    {
        var prev = new Dictionary<Vector2Int, Vector2Int>();
        var q = new Queue<Vector2Int>();

        prev[from] = from;
        q.Enqueue(from);

        Vector2Int[] dirs = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

        while (q.Count > 0)
        {
            var cur = q.Dequeue();
            if (cur == to) break;

            foreach (var d in dirs)
            {
                var n = cur + d;
                if (prev.ContainsKey(n)) continue;
                if (!CanWalk(n, to)) continue;
                prev[n] = cur;
                q.Enqueue(n);
            }
        }

        if (!prev.ContainsKey(to)) return null;

        var path = new List<Vector2Int>();
        var p = to;
        while (p != from)
        {
            path.Add(p);
            p = prev[p];
        }
        path.Add(from);
        path.Reverse();
        return path;
    }

    bool CanWalk(Vector2Int c, Vector2Int goal)
    {
        if (c == goal) return true;
        char ch = CharAt(c);
        return ch != '#' && ch != 'S' && ch != 'T' && ch != 'F' && ch != 'A' && ch != 'B' && ch != 'X' && ch != 'P' && ch != 'Y' && ch != 'U' && ch != 'y' && ch != 'Q' && ch != 'L' && ch != 'R' && ch != 'Z' && ch != 'G';
    }

    Customer CustomerAt(Vector2Int tableCell, string want = null)
    {
        Customer best = null;
        int bestScore = 99;

        foreach (var c in customers)
        {
            if (!c.seated) continue;

            int d = Mathf.Abs(c.seat.x - tableCell.x) + Mathf.Abs(c.seat.y - tableCell.y);
            if (d > 3) continue;

            // 同一桌上一家人各点各的，手里这碗先找点它的人
            int score = d + (want != null && c.want == want ? 0 : 6);

            if (score < bestScore) { bestScore = score; best = c; }
        }

        return best;
    }

    void RemoveCustomer(Customer c)
    {
        customers.Remove(c);
        if (c.label != null) Destroy(c.label.gameObject);
        if (c.quote != null) Destroy(c.quote.gameObject);
        if (c.barBack != null) Destroy(c.barBack);
        if (c.barFill != null) Destroy(c.barFill);
        if (c.go != null) Destroy(c.go);
    }

    void ClearCustomers()
    {
        foreach (var c in customers)
        {
            if (c.label != null) Destroy(c.label.gameObject);
            if (c.quote != null) Destroy(c.quote.gameObject);
            if (c.barBack != null) Destroy(c.barBack);
            if (c.barFill != null) Destroy(c.barFill);
            if (c.go != null) Destroy(c.go);
        }
        customers.Clear();
        ClearParties();
    }

    void ClearParties()
    {
        parties.Clear();
    }

    void UpdateLabels()
    {
        if (cam == null || canvasRect == null) return;

        bool show = room == Room.Dining && !cardOpen;

        foreach (var c in customers)
        {
            if (c.label == null || c.go == null) continue;

            if (c.label.gameObject.activeSelf != show) c.label.gameObject.SetActive(show);
            if (c.quote != null && c.quote.gameObject.activeSelf != show) c.quote.gameObject.SetActive(show);
            if (!show) continue;

            Vector3 sp = cam.WorldToScreenPoint(c.go.transform.position + new Vector3(0f, 1.32f, 0f));
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, sp, null, out var local))
            {
                c.label.rectTransform.anchoredPosition = local;
                if (c.quote != null) c.quote.rectTransform.anchoredPosition = local + new Vector2(0f, 26f);
            }
        }

        // 帮手头顶的名字
        ShowHelperLabel(waiter, !cardOpen);
        ShowHelperLabel(hostess, !cardOpen);
        ShowHelperLabel(chef, !cardOpen);
        ShowHelperLabel(packer, !cardOpen);
        ShowHelperLabel(rider, !cardOpen);
    }

    void ShowHelperLabel(Helper h, bool show)
    {
        if (h == null || h.label == null || h.go == null) return;

        if (h.label.gameObject.activeSelf != show) h.label.gameObject.SetActive(show);
        if (!show) return;

        Vector3 sp = cam.WorldToScreenPoint(h.go.transform.position + new Vector3(0f, 0.92f, 0f));
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, sp, null, out var local))
            h.label.rectTransform.anchoredPosition = local;
    }

    void SpawnPiggy()
    {
        // 存钱罐摆在灶房，靠墙的角落
        var cell = PiggyCell;

        var go = new GameObject("Piggy");
        go.transform.SetParent(worldRoot, false);
        go.transform.position = CellToWorld(cell) + new Vector3(0f, 0.62f, 0f);

        pig = go.AddComponent<SpriteRenderer>();
        pig.sprite = coins >= Goal
            ? Art.Get("obj_piggy_broken", SpriteFactory.PiggyBroken)
            : Art.Get("obj_piggy", SpriteFactory.Piggy);
        pig.sortingOrder = SortOrder(cell) + 6;
    }

    IEnumerator SmashFlow()
    {
        busy = true;
        storyDone = true;
        Audio.StopBgm();
        ClearCustomers();

        if (pig != null) pig.sprite = SpriteFactory.PiggyBroken();

        yield return StartCoroutine(dialogue.Play(Lines.SmashLine));
        yield return StartCoroutine(ShowCard(false, Lines.NoteText, Lines.NoteCite, 3.2f));
        yield return StartCoroutine(BlurIn(1.2f));

        // 时代之声：音乐停，只剩收音机底噪
        Audio.PlayAmbience("amb_radio");
        yield return StartCoroutine(ShowCard(false, Lines.RadioText, Lines.RadioCite, 4.4f));
        yield return StartCoroutine(ShowCard(true, Lines.PolicyText, Lines.PolicyCite, 4.6f));
        Audio.StopAmbience();

        captionText.fontSize = 30;
        captionCite.fontSize = 20;
        yield return StartCoroutine(ShowCard(false, Lines.EndTitle + "\n\n完", "空格 继续", 999f));

        yield return StartCoroutine(StartChapter2());
    }

    // =====================================================================
    //  第二章流程
    // =====================================================================

    // =====================================================================
    //  第四章流程
    // =====================================================================

    IEnumerator StartChapter4()
    {
        if (dialogue != null) dialogue.Stop();

        chapter = 4;

        // 挂推荐位花掉的一百二，从手机余额里扣；钱和雇过的人都带过来
        coins = Mathf.Max(0, coins - Chapter3.GoalCoins);

        rating = 4.6f;
        ice = 2;

        orders.Clear();
        orderTimer = 14f;
        storyDone = false;
        busy = false;
        cardOpen = false;
        dinePass.Clear();
        deliveryPass.Clear();
        carrying = null;
        if (signUI != null) signUI.Stop();
        if (finaleUI != null) finaleUI.Stop();
        if (packUI != null) packUI.Stop();
        if (coldUI != null) coldUI.Stop();
        ClearCustomers();
        ResetChapter4Run();

        if (captionRoot != null) captionRoot.gameObject.SetActive(false);
        if (policyRoot != null) policyRoot.gameObject.SetActive(false);
        if (blurImage != null)
        {
            var c = blurImage.color;
            c.a = 0f;
            blurImage.color = c;
        }

        captionText.fontSize = 26;
        captionText.alignment = TextAnchor.MiddleCenter;
        captionCite.fontSize = 20;
        if (cam != null) cam.orthographicSize = 5.625f;

        BuildRoom(Room.Dining, new Vector2Int(10, 5));
        RefreshHud();

        yield return StartCoroutine(dialogue.Play(Chapter4.Intro));
        yield return StartCoroutine(ShowCard(false, Chapter4.Title, Chapter4.Subtitle, 4f));
        Toast("招待 " + Chapter4.GoalTables + " 桌，其中 " + Chapter4.GoalParties + " 桌合桌");
    }

    void ResetChapter4Run()
    {
        tablesDone = 0;
        partiesDone = 0;
        singlesServedSinceParty = 0;
        spawnTimer = 2.5f;
        goalAnnounced = false;
        partyIntroShown = false;
        ClearParties();
    }

    /// <summary>开发期验收：把坐着的客人一次招待完</summary>
    void DebugServeAll()
    {
        if (chapter != 4 || storyDone) return;

        var list = new List<Customer>(customers);
        foreach (var c in list)
        {
            if (c == null || !c.seated) continue;
            int pay = 10;
            money += pay;
            SettleCustomer(c, pay, true);
            RemoveCustomer(c);
        }

        RefreshHud();
        Debug.Log("[DSH] served all: tables=" + tablesDone + " parties=" + partiesDone);
    }

    /// <summary>开发期验收：直接拉一家人进来</summary>
    void DebugSpawnParty()
    {
        if (chapter != 4 || storyDone) return;
        Debug.Log("[DSH] spawn party -> " + TrySpawnParty());
    }

    /// <summary>开发期验收：摆成“一路打过来”的状态（钱 + 四个员工）</summary>
    void DebugSetupPlayedThrough()
    {
        money = 120;
        coins = 0;
        hasWaiter = hasHostess = hasChef = hasPacker = true;

        SpawnHelpers();
        RefreshHud();
        Toast("调试：钱和员工按通关状态");
        Debug.Log("[DSH] played-through setup: money=" + money + " staff=" + hasWaiter + hasHostess + hasChef + hasPacker);
    }

    // ---------------- 开发期：食材柜 / 摆碗验收 ----------------

    void DebugGiveIngredients()
    {
        AddItem('n'); AddItem('n');
        AddItem('g'); AddItem('e'); AddItem('m'); AddItem('o');
        RefreshHud();
        Toast("调试：篮子里放了料");
    }

    void DebugGivePantry()
    {
        StoreInPantry('n', 5);
        StoreInPantry('g', 3);
        StoreInPantry('e', 3);
        StoreInPantry('m', 2);
        StoreInPantry('o', 2);
        RefreshHud();
        Toast("调试：柜子里放了料");
    }

    void DebugGiveBowl()
    {
        AddToHand("光面", 3, 5);
    }

    void DebugGoPass()
    {
        var stand = chapter >= 3 ? new Vector2Int(7, 5) : new Vector2Int(9, 3);
        BuildRoom(Room.Kitchen, stand);
        player.facing = Vector2Int.up;
        Toast("调试：堂食台前");
    }

    void DebugGoPantry()
    {
        BuildRoom(Room.Kitchen, new Vector2Int(17, 7));
        player.facing = Vector2Int.up;
        Toast("调试：食材柜前");
    }

    void DebugGoStove()
    {
        BuildRoom(Room.Kitchen, new Vector2Int(3, 8));
        player.facing = Vector2Int.up;
        Toast("调试：灶台前");
    }

    /// <summary>开发期：第四章从开头直接跳到打烊结局</summary>
    void DebugStartChapter4Ending()
    {
        StopAllCoroutines();
        CloseTitleForDebug();

        if (dialogue != null) dialogue.Stop();
        if (cook != null) cook.Stop();
        if (signUI != null) signUI.Stop();
        if (finaleUI != null) finaleUI.Stop();
        if (packUI != null) packUI.Stop();
        if (coldUI != null) coldUI.Stop();

        if (captionRoot != null) captionRoot.gameObject.SetActive(false);
        if (policyRoot != null) policyRoot.gameObject.SetActive(false);
        if (selectRoot != null) selectRoot.gameObject.SetActive(false);
        if (blurImage != null)
        {
            var c = blurImage.color;
            c.a = 0f;
            blurImage.color = c;
        }
        if (cam != null) cam.orthographicSize = 5.625f;

        captionText.fontSize = 26;
        captionText.alignment = TextAnchor.MiddleCenter;
        captionCite.fontSize = 20;

        busy = false;
        storyDone = false;
        cardOpen = false;
        StartCoroutine(ClosingFlow());
        Toast("调试：跳到打烊结局");
    }

    /// <summary>开发期：直接播放结尾演出</summary>
    void DebugPlayFinale()
    {
        StopAllCoroutines();
        CloseTitleForDebug();

        if (dialogue != null) dialogue.Stop();
        if (cook != null) cook.Stop();
        if (signUI != null) signUI.Stop();
        if (finaleUI != null) finaleUI.Stop();
        if (packUI != null) packUI.Stop();
        if (coldUI != null) coldUI.Stop();

        if (captionRoot != null) captionRoot.gameObject.SetActive(false);
        if (policyRoot != null) policyRoot.gameObject.SetActive(false);
        if (selectRoot != null) selectRoot.gameObject.SetActive(false);
        if (blurImage != null)
        {
            var c = blurImage.color;
            c.a = 0f;
            blurImage.color = c;
        }

        busy = true;
        storyDone = true;
        if (finaleUI == null) BuildFinale();
        if (finaleUI != null) StartCoroutine(finaleUI.Play());
    }

    // ---------------- 打烊 ----------------

    IEnumerator ClosingFlow()
    {
        if (storyDone) yield break;

        busy = true;
        storyDone = true;
        goalAnnounced = true;
        Audio.StopBgm();
        ClearCustomers();

        // 打烊了，台面上的单和碗都收掉
        orders.Clear();
        dinePass.Clear();
        deliveryPass.Clear();
        carrying = null;
        ShowCarry();
        RefreshPass();

        StopToast();
        if (promptText != null) promptText.text = "";
        if (marker != null) marker.gameObject.SetActive(false);

        yield return StartCoroutine(dialogue.Play(Chapter4.Closing));

        // 帮手一个一个走
        yield return StartCoroutine(HelpersLeave());

        yield return StartCoroutine(dialogue.Play(new[] { new Line("", Chapter4.AloneLine) }));

        // 给自己下一碗
        int broth = 0, topping = 0, heat = 0;
        yield return StartCoroutine(signUI.Play((a, b, c) => { broth = a; topping = b; heat = c; }));

        Toast("一碗　" + Chapter4.Broths[broth] + "　" + Chapter4.Toppings[topping] + "　" + Chapter4.Heats[heat]);
        yield return new WaitForSeconds(1.4f);

        // 结尾自动演出：一碗面 → 一条巷子 → 一座城 → 一个时代
        if (finaleUI == null) BuildFinale();
        if (finaleUI != null)
            yield return StartCoroutine(finaleUI.Play());
    }

    IEnumerator HelpersLeave()
    {
        for (int i = 0; i < Chapter4.HelpersLeave.Length; i++)
        {
            var line = Chapter4.HelpersLeave[i];
            if (!HelperHired(line.who)) continue;

            yield return StartCoroutine(dialogue.Play(new[] { line }));
            DismissHelper(line.who);
            yield return new WaitForSeconds(0.2f);
        }
    }

    /// <summary>这个人这一局有没有雇过。骑手是平台的，不算雇佣。</summary>
    bool HelperHired(string who)
    {
        switch (who)
        {
            case "服务员": return hasWaiter;
            case "招待": return hasHostess;
            case "打包员": return hasPacker;
            case "大厨": return hasChef;
            case "骑手": return true;
        }
        return true;
    }

    void DismissHelper(string who)
    {
        Helper h = who == "服务员" ? waiter
                 : who == "招待" ? hostess
                 : who == "打包员" ? packer
                 : who == "大厨" ? chef
                 : who == "骑手" ? rider
                 : null;

        if (h == null) return;

        if (h.label != null) Destroy(h.label.gameObject);
        if (h.go != null) Destroy(h.go);

        if (h == waiter) waiter = null;
        if (h == hostess) hostess = null;
        if (h == chef) chef = null;
        if (h == packer) packer = null;
        if (h == rider) rider = null;
    }

    /// <summary>调试跳章时把开场标题和黑幕一起收掉</summary>
    void CloseTitleForDebug()
    {
        titleOpen = false;
        titleShown = true;
        if (titleRoot != null) titleRoot.gameObject.SetActive(false);
        if (fadeImage != null)
        {
            var c = fadeImage.color;
            c.a = 0f;
            fadeImage.color = c;
        }
    }

    /// <summary>测试用：直接跳第四章</summary>
    void DebugJumpChapter4()
    {
        StopAllCoroutines();
        CloseTitleForDebug();
        if (dialogue != null) dialogue.Stop();
        if (cook != null) cook.Stop();
        if (signUI != null) signUI.Stop();
        if (finaleUI != null) finaleUI.Stop();
        if (packUI != null) packUI.Stop();
        if (coldUI != null) coldUI.Stop();

        chapter = 4;
        coins = Mathf.Max(0, coins - Chapter3.GoalCoins);
        rating = 4.6f;
        ice = 2;
        orders.Clear();
        orderTimer = 14f;
        storyDone = false;
        busy = false;
        cardOpen = false;
        ClearCustomers();
        ResetChapter4Run();
        dinePass.Clear();
        deliveryPass.Clear();
        carrying = null;

        if (captionRoot != null) captionRoot.gameObject.SetActive(false);
        if (policyRoot != null) policyRoot.gameObject.SetActive(false);
        if (blurImage != null)
        {
            var c = blurImage.color;
            c.a = 0f;
            blurImage.color = c;
        }

        captionText.fontSize = 26;
        captionText.alignment = TextAnchor.MiddleCenter;
        captionCite.fontSize = 20;
        if (cam != null) cam.orthographicSize = 5.625f;

        BuildRoom(Room.Dining, new Vector2Int(10, 5));
        RefreshHud();
        Toast("调试：第四章");
    }

    /// <summary>测试用：跳到第三章</summary>
    void DebugJumpChapter3()
    {
        StopAllCoroutines();
        CloseTitleForDebug();
        if (dialogue != null) dialogue.Stop();
        if (cook != null) cook.Stop();

        chapter = 3;
        coins = Mathf.Max(0, coins - Chapter2.GoalCoins);
        rating = 4.6f;
        ice = 2;
        orders.Clear();
        storyDone = false;
        busy = false;
        cardOpen = false;

        dinePass.Clear();
        deliveryPass.Clear();
        carrying = null;
        ClearCustomers();

        if (captionRoot != null) captionRoot.gameObject.SetActive(false);
        if (policyRoot != null) policyRoot.gameObject.SetActive(false);
        if (selectRoot != null) selectRoot.gameObject.SetActive(false);
        if (blurImage != null)
        {
            var c = blurImage.color;
            c.a = 0f;
            blurImage.color = c;
        }

        BuildRoom(Room.Dining, new Vector2Int(10, 5));
        RefreshHud();
        Toast("调试：第三章");
    }

    /// <summary>测试用：跳过第一章，直接进第二章（不放开场对白）</summary>
    void DebugJumpChapter2()
    {
        StopAllCoroutines();
        CloseTitleForDebug();
        if (dialogue != null) dialogue.Stop();
        if (cook != null) cook.Stop();

        chapter = 2;
        storyDone = false;
        busy = false;
        cardOpen = false;

        ClearCustomers();
        if (captionRoot != null) captionRoot.gameObject.SetActive(false);
        if (policyRoot != null) policyRoot.gameObject.SetActive(false);
        if (selectRoot != null) selectRoot.gameObject.SetActive(false);
        if (blurImage != null)
        {
            var c = blurImage.color;
            c.a = 0f;
            blurImage.color = c;
        }

        dinePass.Clear();
        deliveryPass.Clear();
        carrying = null;
        RefreshPass();
        ShowCarry();

        BuildRoom(Room.Dining, new Vector2Int(10, 5));
        RefreshHud();

        Toast("调试：第二章　目标 " + Chapter2.GoalCoins);
    }

    IEnumerator StartChapter2()
    {
        chapter = 2;

        // 钱、存钱罐、雇过的人都从上一章带过来：不重置
        storyDone = false;
        busy = false;
        ClearCustomers();

        // 把第一章结尾那层虚化退掉
        if (blurImage != null)
        {
            float t = 0f;
            var c = blurImage.color;
            float from = c.a;
            while (t < 0.8f)
            {
                t += Time.deltaTime;
                c.a = Mathf.Lerp(from, 0f, t / 0.8f);
                blurImage.color = c;
                yield return null;
            }
        }

        BuildRoom(Room.Dining, new Vector2Int(10, 5));
        RefreshHud();

        yield return StartCoroutine(dialogue.Play(Chapter2.Intro));

        yield return StartCoroutine(ShowCard(false, Chapter2.Title, Chapter2.Subtitle, 4f));
        Toast("第二章　攒够 " + Chapter2.GoalCoins + " 元，请装修队");
    }

    IEnumerator RenovationFlow()
    {
        busy = true;
        storyDone = true;
        Audio.StopBgm();
        ClearCustomers();

        yield return StartCoroutine(ShowCard(false, Chapter2.RenovationCards[0], "", 3.4f));
        yield return StartCoroutine(ShowCard(false, Chapter2.RenovationCards[1], "", 3.8f));
        yield return StartCoroutine(ShowCard(false, Chapter2.RenovationCards[2], "", 3.8f));
        yield return StartCoroutine(ShowCard(false, Chapter2.RenovationCards[3], "", 3.4f));

        yield return StartCoroutine(BlurIn(0.8f));
        Audio.PlayAmbience("amb_radio", 0.10f);

        yield return StartCoroutine(ShowCard(false, Chapter2.TearLine, "", 4.2f));
        yield return StartCoroutine(ShowCard(false, Chapter2.NoteText, Chapter2.NoteCite, 7.5f));

        Audio.StopAmbience();
        yield return StartCoroutine(ShowCard(false, Chapter2.EndText, "", 5.5f));

        // 时代之声：电视亮起来
        Audio.PlayAmbience("amb_radio", 0.12f);
        yield return StartCoroutine(ShowCard(false, Chapter2.RadioText, Chapter2.RadioCite, 4.6f));
        yield return StartCoroutine(ShowCard(true, Chapter2.PolicyText, Chapter2.PolicyCite, 5f));
        Audio.StopAmbience();

        captionText.fontSize = 30;
        captionCite.fontSize = 20;
        yield return StartCoroutine(ShowCard(false, Chapter2.EndTitle + "\n\n完", "空格 继续", 999f));

        yield return StartCoroutine(StartChapter3());
    }

    // =====================================================================
    //  第三章流程
    // =====================================================================

    IEnumerator StartChapter3()
    {
        chapter = 3;

        // 装修花掉的七十，从存钱罐里扣；剩下的钱、雇过的人都带过来
        coins = Mathf.Max(0, coins - Chapter2.GoalCoins);

        rating = 4.6f;
        ice = 2;
        orders.Clear();
        storyDone = false;
        busy = false;
        dinePass.Clear();
        deliveryPass.Clear();
        carrying = null;

        if (blurImage != null)
        {
            var c = blurImage.color;
            c.a = 0f;
            blurImage.color = c;
        }

        BuildRoom(Room.Dining, new Vector2Int(10, 5));
        RefreshHud();

        yield return StartCoroutine(dialogue.Play(Chapter3.Intro));
        yield return StartCoroutine(ShowCard(false, Chapter3.Title, Chapter3.Subtitle, 4f));
        Toast("存够 " + Chapter3.GoalCoins + " 元，评分做到 " + Chapter3.GoalRating.ToString("0.0"));
    }

    IEnumerator EndFlow3()
    {
        busy = true;
        storyDone = true;
        Audio.StopBgm();
        ClearCustomers();

        yield return StartCoroutine(ShowCard(false, Chapter3.EndCards[0], "", 3.4f));
        yield return StartCoroutine(ShowCard(false, Chapter3.EndCards[1], "", 3.6f));
        yield return StartCoroutine(ShowCard(false, Chapter3.EndCards[2], "", 3.6f));
        yield return StartCoroutine(ShowCard(false, Chapter3.EndCards[3], "", 3.2f));

        yield return StartCoroutine(BlurIn(0.8f));
        yield return StartCoroutine(ShowCard(false, Chapter3.LedgerLine, "", 3.4f));
        yield return StartCoroutine(ShowCard(false, Chapter3.LedgerNote, Chapter3.LedgerCite, 7f));

        Audio.PlayAmbience("amb_radio", 0.12f);
        yield return StartCoroutine(ShowCard(false, Chapter3.RadioText, Chapter3.RadioCite, 4.6f));
        yield return StartCoroutine(ShowCard(true, Chapter3.PolicyText, Chapter3.PolicyCite, 5f));
        Audio.StopAmbience();

        yield return StartCoroutine(ShowCard(false, Chapter3.LastLine, "", 6f));

        captionText.fontSize = 30;
        captionCite.fontSize = 20;
        yield return StartCoroutine(ShowCard(false, Chapter3.EndTitle + "\n\n完", Chapter3.NextChapterHint, 999f));

        yield return StartCoroutine(StartChapter4());
    }

    void BuildBlur()
    {
        var rt = UIKit.Full(canvas.transform, Color.white);
        blurImage = rt.GetComponent<Image>();
        blurImage.sprite = SpriteFactory.BlurVignette();
        blurImage.type = Image.Type.Simple;
        blurImage.raycastTarget = false;

        var c = Color.white;
        c.a = 0f;
        blurImage.color = c;
    }

    IEnumerator BlurIn(float dur)
    {
        float t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / dur);

            var c = blurImage.color;
            c.a = k;
            blurImage.color = c;

            if (cam != null) cam.orthographicSize = Mathf.Lerp(5.625f, 5.95f, k);
            yield return null;
        }
    }

    IEnumerator ShowCard(bool white, string text, string cite, float hold, bool forever = false)
    {
        var root = white ? policyRoot : captionRoot;
        var main = white ? policyText : captionText;
        var sub = white ? policyCite : captionCite;

        main.text = TextOverrides.Apply(text);
        sub.text = TextOverrides.Apply(cite);
        cardOpen = true;
        Audio.Sfx("sfx_page", 0.7f);
        root.gameObject.SetActive(true);

        if (forever) yield break;

        // 等一帧：不然结束对话的那次空格会顺手把这张卡也点掉
        yield return null;

        float t = 0f;
        while (t < hold)
        {
            if (Input.GetKeyDown(KeyCode.Space))
            {
                root.gameObject.SetActive(false);
                cardOpen = false;
                yield break;
            }
            t += Time.deltaTime;
            yield return null;
        }

        root.gameObject.SetActive(false);
        cardOpen = false;
    }

    // =====================================================================
    //  地图
    // =====================================================================

    void BuildRoom(Room target, Vector2Int spawn)
    {
        room = target;

        switch (target)
        {
            case Room.Dining: BuildMap(DiningMap, true, spawn); break;
            case Room.Kitchen: BuildMap(chapter >= 3 ? KitchenMap3 : KitchenMap, true, spawn); break;
            default:
                BuildMap(chapter == 4 ? AlleyMap4
                       : chapter == 3 ? AlleyMap3
                       : chapter == 2 ? AlleyMap2 : AlleyMap, false, spawn);
                break;
        }

        // 老陈不在了，客人自己会来
        pig = null;
        if (customerRoot != null) customerRoot.gameObject.SetActive(target == Room.Dining);
        if (target == Room.Kitchen && chapter != 4) SpawnPiggy();

        Decorate(target);
        SetTint(target);
        SpawnAmbient(target);

        Audio.PlayBgm("bgm_day");
        if (target == Room.Alley)
        {
            if (chapter == 1) Audio.PlayAmbience("amb_wind", 0.20f, Chapter1SnowPitch); // 冬天，雪声 0.1 倍速
            else if (chapter == 3) Audio.PlayAmbience("amb_cicada", 0.14f); // 夏天，蝉
            else Audio.PlayAmbience("amb_crowd", 0.16f);                 // 春天，集市声
        }
        else if (target == Room.Dining) Audio.PlayAmbience("amb_crowd", 0.24f);
        else Audio.PlayAmbience("amb_crowd", 0.12f);

        // 老房间的碗精灵跟着 worldRoot 一起没了，重画一遍
        passSprites.Clear();
        RefreshPass();
        if (carrying != null) ShowCarry();
        else if (carrySprite != null) { Destroy(carrySprite); carrySprite = null; }

        SpawnHelpers();
    }

    // =====================================================================
    //  氛围
    // =====================================================================

    void BuildTint()
    {
        var rt = UIKit.Full(canvas.transform, new Color(1f, 0.84f, 0.62f, 0.10f));
        tintImage = rt.GetComponent<Image>();
    }

    void SetTint(Room r)
    {
        if (tintImage == null) return;

        // 秋：暖橙　夏：金黄　春：暖绿　冬：雪光
        if (chapter == 4)
        {
            tintImage.color = r == Room.Alley
                ? new Color(1f, 0.72f, 0.42f, 0.22f)
                : new Color(1f, 0.80f, 0.56f, 0.16f);
            return;
        }

        if (chapter == 3)
        {
            tintImage.color = r == Room.Alley
                ? new Color(1f, 0.94f, 0.62f, 0.20f)
                : r == Room.Kitchen
                    ? new Color(1f, 0.90f, 0.66f, 0.14f)
                    : new Color(1f, 0.95f, 0.72f, 0.13f);
            return;
        }

        if (r == Room.Dining)
            tintImage.color = chapter == 2
                ? new Color(1f, 0.86f, 0.64f, 0.10f)
                : new Color(0.86f, 0.92f, 1f, 0.12f);
        else if (r == Room.Kitchen)
            tintImage.color = chapter == 2
                ? new Color(1f, 0.72f, 0.48f, 0.16f)
                : new Color(0.88f, 0.92f, 1f, 0.16f);
        else tintImage.color = chapter == 2
            ? new Color(1f, 1f, 0.72f, 0.17f)                           // 春天：暖黄绿
            : new Color(0.84f, 0.90f, 1f, 0.15f);                       // 冬天：雪光
    }

    void SpawnAmbient(Room r)
    {
        glow = null;
        steam.Clear();
        rain.Clear();
        petals.Clear();
        snow.Clear();

        if (r == Room.Kitchen)
        {
            var go = new GameObject("glow");
            go.transform.SetParent(worldRoot, false);
            go.transform.position = new Vector3(3f, 8.8f, 0f);
            go.transform.localScale = Vector3.one * 2.4f;

            glow = go.AddComponent<SpriteRenderer>();
            glow.sprite = SpriteFactory.SoftGlow();
            glow.sortingOrder = 200;

            SpawnSteam(new Vector3(2.8f, 9.2f, 0f));
            SpawnSteam(new Vector3(3.4f, 9.2f, 0f));
            SpawnSteam(new Vector3(3.1f, 9.4f, 0f));
        }
        else if (r == Room.Dining)
        {
            LightPool(3f, 10f);
            LightPool(16f, 10f);
        }
        else
        {
            if (chapter == 1) for (int i = 0; i < 42; i++) SpawnSnow();
            else for (int i = 0; i < (chapter == 4 ? 40 : 34); i++) SpawnPetal();
        }
    }

    void SpawnSnow()
    {
        var go = new GameObject("snow");
        go.transform.SetParent(worldRoot, false);
        go.transform.position = new Vector3(Random.Range(0f, 19f), Random.Range(0.5f, 10.5f), 0f);
        go.transform.localScale = Vector3.one * Random.Range(0.5f, 1.1f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = SpriteFactory.Snow();
        sr.sortingOrder = 360;

        snow.Add(sr);
    }

    void SpawnPetal()
    {
        var go = new GameObject("petal");
        go.transform.SetParent(worldRoot, false);
        go.transform.position = new Vector3(Random.Range(0f, 19f), Random.Range(0.5f, 10f), 0f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 360;

        // 春：粉花瓣　夏：金光斑　秋：落叶
        if (chapter == 4)
        {
            sr.sprite = Art.Get("fx_leaf", SpriteFactory.FallingLeaf);
            sr.transform.localScale = Vector3.one * Random.Range(0.65f, 1.15f);
            sr.color = Color.Lerp(
                new Color(1f, 0.66f, 0.22f),
                new Color(0.86f, 0.30f, 0.12f),
                Random.value);
        }
        else
        {
            sr.sprite = SpriteFactory.Petal();
            sr.color = chapter == 3
                ? new Color(1f, 0.76f, 0.32f, 0.85f)
                : new Color(1f, 1f, 1f, 1f);
        }

        petals.Add(sr);
    }

    void LightPool(float x, float y)
    {
        var go = new GameObject("lightpool");
        go.transform.SetParent(worldRoot, false);
        go.transform.position = new Vector3(x, y, 0f);
        go.transform.localScale = Vector3.one * 1.9f;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = SpriteFactory.SoftGlow();
        sr.sortingOrder = 200;
    }

    void SpawnSteam(Vector3 pos)
    {
        var go = new GameObject("steam");
        go.transform.SetParent(worldRoot, false);
        go.transform.position = pos;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = SpriteFactory.SteamPuff();
        sr.sortingOrder = 300;

        var c = sr.color;
        c.a = 0.45f;
        sr.color = c;

        steam.Add(sr);
    }

    void SpawnRain()
    {
        var go = new GameObject("rain");
        go.transform.SetParent(worldRoot, false);
        go.transform.position = new Vector3(Random.Range(-1f, 21f), Random.Range(-1f, 12f), 0f);
        go.transform.localScale = new Vector3(0.5f, 3.2f, 1f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = SpriteFactory.RainDrop();
        sr.sortingOrder = 350;

        rain.Add(go.transform);
    }

    void UpdateAmbient()
    {
        ambT += Time.deltaTime;

        // 第三章的落地风扇，扇头慢慢转
        if (fanSprite != null) fanSprite.Rotate(0f, 0f, -240f * Time.deltaTime);

        if (glow != null)
        {
            var c = glow.color;
            c.a = 0.55f + Mathf.Sin(ambT * 6.5f) * 0.10f;
            glow.color = c;
        }

        for (int i = 0; i < steam.Count; i++)
        {
            var sr = steam[i];
            if (sr == null) continue;

            var p = sr.transform.position;
            p.y += Time.deltaTime * 0.38f;

            var c = sr.color;
            c.a -= Time.deltaTime * 0.20f;

            if (c.a <= 0f || p.y > 10.4f)
            {
                p.y = 9.2f;
                c.a = 0.45f;
            }

            sr.color = c;
            sr.transform.position = p;
        }

        for (int i = 0; i < rain.Count; i++)
        {
            var t = rain[i];
            if (t == null) continue;

            var p = t.position;
            p.y -= Time.deltaTime * 7f;

            if (p.y < -1.2f)
            {
                p.y = 11.5f;
                p.x = Random.Range(-1f, 21f);
            }

            t.position = p;
        }

        // 春天的花瓣：慢慢飘，带一点横向摆动
        for (int i = 0; i < petals.Count; i++)
        {
            var sr = petals[i];
            if (sr == null) continue;

            var p = sr.transform.position;
            p.y -= Time.deltaTime * 0.55f;
            p.x += Mathf.Sin(ambT * 1.3f + i) * Time.deltaTime * 0.35f;

            if (p.y < -0.8f)
            {
                p.y = 11.2f;
                p.x = Random.Range(0f, 19f);
            }

            sr.transform.position = p;
        }

        // 冬天的雪：落得慢，会被风推着走
        for (int i = 0; i < snow.Count; i++)
        {
            var sr = snow[i];
            if (sr == null) continue;

            var p = sr.transform.position;
            p.y -= Time.deltaTime * 0.85f;
            p.x += (0.35f + Mathf.Sin(ambT * 0.7f + i * 0.6f) * 0.45f) * Time.deltaTime;

            if (p.y < -0.8f || p.x > 20f)
            {
                p.y = 11.2f;
                p.x = Random.Range(-1f, 19f);
            }

            sr.transform.position = p;
        }
    }

    void Decorate(Room r)
    {
        fanSprite = null;

        if (r == Room.Dining && chapter >= 3)
        {
            // 装修后：吊灯、黑框窗、门口那块老木牌留着
            for (int i = 0; i < 3; i++)
            {
                int x = 4 + i * 5;
                Decor(Art.Get("decor_lamp", SpriteFactory.PendantLamp), x, 10, 2);
                LightPool(x, 9.6f);
            }

            if (chapter == 4)
                Decor(Art.Get("decor_window_autumn", SpriteFactory.WindowAutumn), 10, 10);
            else
                Decor(Art.Get("decor_window_view", SpriteFactory.WindowView), 10, 10);

            Decor(Art.Get("decor_woodsign", SpriteFactory.WoodSign), 1, 10);
            Decor(Art.Get("decor_flower", SpriteFactory.FlowerPot), 18, 2);
            Decor(Art.Get("decor_flower", SpriteFactory.FlowerPot), 1, 2);

            Decor(Art.Get("decor_mat", SpriteFactory.Doormat), 9, 1, -960);
            Decor(Art.Get("decor_mat", SpriteFactory.Doormat), 10, 1, -960);
            Decor(Art.Get("decor_phone", SpriteFactory.Radio), 13, 1, 3);

            // 门口的竹帘
            Decor(Art.Get("decor_bamboo", SpriteFactory.BambooCurtain), 9, 0, 3);
            Decor(Art.Get("decor_bamboo", SpriteFactory.BambooCurtain), 10, 0, 3);

            if (chapter == 3)
            {
                // 夏天：靠墙一台落地风扇，只有第三章开
                var fanBase = Decor(Art.Get("decor_fan_base", SpriteFactory.StandingFanBase), 17, 6, 1);
                if (fanBase != null)
                {
                    var headGo = new GameObject("fan_head");
                    headGo.transform.SetParent(fanBase.transform, false);
                    headGo.transform.localPosition = new Vector3(0f, 0.55f, 0f);

                    var headSr = headGo.AddComponent<SpriteRenderer>();
                    headSr.sprite = Art.Get("decor_fan_head", SpriteFactory.StandingFanHead);
                    headSr.sortingOrder = SortOrder(new Vector2Int(17, 6)) + 3;

                    fanSprite = headGo.transform;
                }

                Puddle(6, 3);
            }
            else
            {
                // 中秋：两对灯笼、墙上贴月亮、桌上一碟月饼、柜台上一个礼盒
                int[] lanternX = { 2, 3, 16, 17 };
                foreach (int x in lanternX)
                    Decor(Art.Get("decor_lantern", SpriteFactory.Lantern), x, 10, 1);

                LightPool(2.5f, 9.8f);
                LightPool(16.5f, 9.8f);

                Decor(Art.Get("decor_moon", SpriteFactory.MoonPaper), 12, 10, 1);
                Decor(Art.Get("decor_mooncake", SpriteFactory.MooncakePlate), 7, 7, 3);
                Decor(Art.Get("decor_mooncake", SpriteFactory.MooncakePlate), 14, 4, 3);
                Decor(Art.Get("decor_mooncake_box", SpriteFactory.MooncakeBox), 12, 1, 3);
            }

            return;
        }

        if (r == Room.Dining)
        {
            Decor(Art.Get("decor_lantern", SpriteFactory.Lantern), 3, 10);
            Decor(Art.Get("decor_lantern", SpriteFactory.Lantern), 16, 10);
            Decor(Art.Get("decor_fu", SpriteFactory.FuSign), 1, 10);

            if (chapter == 2)
            {
                Decor(Art.Get("decor_window_view", SpriteFactory.WindowView), 10, 10);
                Decor(Art.Get("decor_window_view", SpriteFactory.WindowView), 8, 10);
                Decor(Art.Get("decor_window_view", SpriteFactory.WindowView), 17, 10);
            }
            else
            {
                Decor(Art.Get("decor_window_frost", SpriteFactory.WindowFrost), 10, 10);
                Decor(Art.Get("decor_window_frost", SpriteFactory.WindowFrost), 8, 10);
                Decor(Art.Get("decor_window_frost", SpriteFactory.WindowFrost), 12, 10);
                Decor(Art.Get("decor_brazier", SpriteFactory.Brazier), 17, 2);
            }

            // 进门的地垫，铺在门里头那一格
            Decor(Art.Get("decor_mat", SpriteFactory.Doormat), 9, 1, -960);
            Decor(Art.Get("decor_mat", SpriteFactory.Doormat), 10, 1, -960);

            // 第一章收音机，第二章换成电视
            if (chapter == 2) Decor(Art.Get("decor_tv", SpriteFactory.OldTV), 13, 1, 3);
            else Decor(Art.Get("decor_radio", SpriteFactory.Radio), 13, 1, 3);
            Decor(Art.Get("decor_calendar", SpriteFactory.Calendar), 13, 10);
            Decor(Art.Get("decor_couplet", SpriteFactory.Couplet), 8, 0);
            Decor(Art.Get("decor_couplet", SpriteFactory.Couplet), 11, 0);
            Decor(Art.Get("decor_photo", SpriteFactory.OldPhoto), 5, 10);

            // 门帘：盖在正门上，走在后面
            Decor(Art.Get("decor_curtain", SpriteFactory.DoorCurtain), 9, 0, 3);
            Decor(Art.Get("decor_curtain", SpriteFactory.DoorCurtain), 10, 0, 3);

            // 桌上的碗筷
            Decor(Art.Get("decor_tableset", SpriteFactory.TableSet), 6, 7, 2);
            Decor(Art.Get("decor_tableset", SpriteFactory.TableSet), 14, 3, 2);

            Puddle(10, 2);
            Puddle(4, 3);
        }
        else if (r == Room.Kitchen)
        {
            if (chapter >= 3)
            {
                // 装修后：排烟罩、大窗、白瓷砖
                Decor(Art.Get("decor_hood", SpriteFactory.RangeHood), 3, 10, 2);

                if (chapter == 4)
                {
                    Decor(Art.Get("decor_window_autumn", SpriteFactory.WindowAutumn), 10, 10);
                    Decor(Art.Get("decor_window_autumn", SpriteFactory.WindowAutumn), 14, 10);
                    Decor(Art.Get("decor_lantern", SpriteFactory.Lantern), 1, 10, 1);
                    Decor(Art.Get("decor_lantern", SpriteFactory.Lantern), 18, 10, 1);
                    Decor(Art.Get("decor_mooncake", SpriteFactory.MooncakePlate), 13, 9, 2);
                    LightPool(1.5f, 9.8f);
                    LightPool(3f, 9.4f);
                }
                else
                {
                    Decor(Art.Get("decor_window_view", SpriteFactory.WindowView), 10, 10);
                    Decor(Art.Get("decor_window_view", SpriteFactory.WindowView), 14, 10);
                    LightPool(3f, 9.4f);
                }

                Decor(Art.Get("decor_calendar", SpriteFactory.Calendar), 7, 10);
                return;
            }

            Decor(Art.Get("decor_window", SpriteFactory.Window), 12, 10);
            if (chapter == 2)
                Decor(Art.Get("decor_window_view", SpriteFactory.WindowView), 10, 10);
            else
                Decor(Art.Get("decor_window_frost", SpriteFactory.WindowFrost), 10, 10);
            Decor(Art.Get("decor_steamer", SpriteFactory.Steamer), 2, 9);
            Decor(Art.Get("decor_chili", SpriteFactory.ChiliString), 6, 10);
            Decor(Art.Get("decor_chili", SpriteFactory.ChiliString), 15, 10);
            Decor(Art.Get("decor_jar", SpriteFactory.Jar), 1, 9);
            Decor(Art.Get("decor_calendar", SpriteFactory.Calendar), 8, 10);
            Decor(Art.Get("decor_wood", SpriteFactory.Firewood), 4, 9);
        }
        else
        {
            Decor(Art.Get("decor_lantern", SpriteFactory.Lantern), 1, 10);
            Decor(Art.Get("decor_lantern", SpriteFactory.Lantern), 18, 10);

            if (chapter == 2)
            {
                Decor(Art.Get("decor_flower", SpriteFactory.FlowerPot), 7, 1);
                Decor(Art.Get("decor_flower", SpriteFactory.FlowerPot), 13, 2);
            }

            if (chapter == 3)
            {
                // 夏天：每个摊子支一顶遮阳篷
                int[] xs = { 2, 6, 10, 14, 18 };
                foreach (int x in xs)
                {
                    Decor(Art.Get("decor_awning", SpriteFactory.Awning), x, 10, 1);
                    Decor(Art.Get("decor_awning", SpriteFactory.Awning), x, 6, 1);
                }
            }

            if (chapter == 4)
            {
                // 秋天：巷口再挂两盏，门口摆两盒月饼，是给晚归的人留的
                Decor(Art.Get("decor_lantern", SpriteFactory.Lantern), 8, 10, 1);
                Decor(Art.Get("decor_lantern", SpriteFactory.Lantern), 11, 10, 1);
                Decor(Art.Get("decor_mooncake_box", SpriteFactory.MooncakeBox), 8, 1, 2);
                Decor(Art.Get("decor_mooncake_box", SpriteFactory.MooncakeBox), 11, 1, 2);

                LightPool(1.5f, 9.8f);
                LightPool(18.5f, 9.8f);
                LightPool(8f, 9.8f);
                LightPool(11f, 9.8f);
            }

            // 冬天：地上是雪堆（画在地图上），不再有积水
        }
    }

    void Puddle(int x, int y)
    {
        var cell = new Vector2Int(x, y);
        var go = MakeSprite("puddle", Art.Get("fx_puddle", SpriteFactory.Puddle), cell, -950);
        go.transform.position = CellToWorld(cell) + new Vector3(0f, -0.18f, 0f);
    }

    GameObject Decor(Sprite sp, int x, int y, int offset = 1)
    {
        var cell = new Vector2Int(x, y);
        return MakeSprite("decor", sp, cell, SortOrder(cell) + offset);
    }

    Sprite FloorFor(bool wooden, int x, int y)
    {
        if (wooden)
        {
            return chapter >= 3
                ? Art.Get("tile_floor_modern", SpriteFactory.TileModern)
                : Art.Get("tile_floor_wood", SpriteFactory.WoodFloor);
        }

        // 巷子：中间一条石板路，两边是草地
        bool path = x >= 8 && x <= 11;
        if (path) return Art.Get("tile_floor_stone", SpriteFactory.StoneFloor);

        // 冬天雪地，秋天干草，春天草地
        if (chapter == 1) return Art.Get("tile_grass_frost", SpriteFactory.GrassFrost);
        if (chapter == 4) return Art.Get("tile_grass_autumn", SpriteFactory.GrassAutumn);
        return Art.Get("tile_grass", SpriteFactory.Grass);
    }

    void BuildMap(string[] rows, bool wooden, Vector2Int spawn)
    {
        foreach (Transform child in worldRoot) Destroy(child.gameObject);
        props.Clear();
        grid = (string[])rows.Clone();

        bool modern = chapter >= 3;

        Sprite floor = wooden
            ? Art.Get("tile_floor_wood", SpriteFactory.WoodFloor)
            : Art.Get("tile_floor_stone", SpriteFactory.StoneFloor);

        Sprite wall;
        if (!wooden)
            wall = chapter == 1
                ? Art.Get("tile_wall", SpriteFactory.Brick)
                : chapter == 4
                    ? Art.Get("tile_wall_autumn", SpriteFactory.BrickAutumn)
                    : Art.Get("tile_wall_spring", SpriteFactory.BrickSpring);
        else if (modern)
            wall = room == Room.Kitchen
                ? Art.Get("tile_wall_k", SpriteFactory.WallTile)
                : Art.Get("tile_wall_m", SpriteFactory.WallPlaster);
        else
            wall = Art.Get("tile_wall", SpriteFactory.Brick);

        Sprite stove = Art.Get("obj_stove", SpriteFactory.Stove);
        Sprite table = modern ? SpriteFactory.TableModern() : Art.Get("obj_table", SpriteFactory.Table);
        Sprite door = modern ? SpriteFactory.DoorGlass() : Art.Get("obj_door", SpriteFactory.Door);
        Sprite chair = modern ? SpriteFactory.ChairModern() : Art.Get("obj_chair", SpriteFactory.Chair);
        Sprite counter = modern ? SpriteFactory.CounterModern() : Art.Get("obj_counter", SpriteFactory.Counter);
        Sprite stall = Art.Get("obj_stall", SpriteFactory.Stall);
        Sprite board = Art.Sheet("chinese_icons", 3, 3, 2, 2) ?? SpriteFactory.Board();
        Sprite crate = Art.Get("obj_crate", SpriteFactory.Crate);
        Sprite shadow = Art.Get("fx_shadow", SpriteFactory.Shadow);
        Sprite vendorA = Art.Get("actor_vendor_a", SpriteFactory.Vendor);
        Sprite vendorB = Art.Get("actor_vendor_b", SpriteFactory.Vendor2);
        Sprite guestA = Art.Get("actor_npc", SpriteFactory.Npc);

        for (int r = 0; r < ROWS; r++)
        {
            for (int c = 0; c < COLS; c++)
            {
                char ch = rows[r][c];
                var cell = new Vector2Int(c, ROWS - 1 - r);

                MakeSprite("floor", FloorFor(wooden, c, cell.y), cell, -1000);

                switch (ch)
                {
                    case '#': MakeSprite("wall", wall, cell, SortOrder(cell)); break;
                    case 'S':
                        MakeSprite("shadow", shadow, cell, -900);
                        MakeSprite("stove", stove, cell, SortOrder(cell));
                        break;
                    case 'T':
                        MakeSprite("shadow", shadow, cell, -900);
                        MakeSprite("table", table, cell, SortOrder(cell));
                        break;
                    case 'C':
                        MakeSprite("shadow", shadow, cell, -900);
                        MakeSprite("chair", chair, cell, SortOrder(cell));
                        break;
                    case 'F':
                        MakeSprite("shadow", shadow, cell, -900);
                        MakeSprite("counter", counter, cell, SortOrder(cell));
                        break;
                    case 'A':
                        MakeSprite("shadow", shadow, cell, -900);
                        MakeSprite("prep", counter, cell, SortOrder(cell));
                        break;
                    case 'P':
                        MakeSprite("shadow", shadow, cell, -900);
                        MakeSprite("pass", counter, cell, SortOrder(cell));
                        break;
                    case 'Q':
                        MakeSprite("shadow", shadow, cell, -900);
                        MakeSprite("delipass", counter, cell, SortOrder(cell));
                        break;
                    case 'G':
                        MakeSprite("shadow", shadow, cell, -900);
                        MakeSprite("pantry", Art.Get("decor_pantry", SpriteFactory.PantryShelf), cell, SortOrder(cell));
                        break;
                    case 'L':
                        MakeSprite("shadow", shadow, cell, -900);
                        MakeSprite("coldbench", SpriteFactory.ColdBench(), cell, SortOrder(cell));
                        break;
                    case 'R':
                        MakeSprite("shadow", shadow, cell, -900);
                        MakeSprite("icebox", SpriteFactory.IceBox(), cell, SortOrder(cell));
                        break;
                    case 'Z':
                        MakeSprite("shadow", shadow, cell, -900);
                        MakeSprite("stove2", stove, cell, SortOrder(cell));
                        break;
                    case 'X':
                        MakeSprite("shadow", shadow, cell, -900);
                        MakeSprite("crate", crate, cell, SortOrder(cell));
                        break;
                    case 'Y':
                    {
                        var treeSpr = chapter == 4
                            ? Art.Get("decor_autumn_tree", SpriteFactory.AutumnTree)
                            : Art.Get("decor_big_tree", SpriteFactory.BigTree);
                        var tree = MakeSprite("bigtree", treeSpr, cell, SortOrder(cell) + 2);
                        tree.transform.position = CellToWorld(cell) + new Vector3(0f, 1.0f, 0f);
                        break;
                    }
                    case 'U':
                        MakeSprite("shadow", shadow, cell, -900);
                        MakeSprite("bush", SpriteFactory.Bush(), cell, SortOrder(cell) + 1);
                        break;
                    case 'y':
                        MakeSprite("shadow", shadow, cell, -900);
                        MakeSprite("baretree", SpriteFactory.BareTree(), cell, SortOrder(cell) + 1);
                        break;
                    case 's':
                        MakeSprite("snowpile", SpriteFactory.SnowPile(), cell, -940);
                        break;
                    case 'l':
                        MakeSprite("leafpile", Art.Get("decor_leaf_pile", SpriteFactory.LeafPile), cell, -940);
                        break;
                    case 'B': MakeSprite("board", board, cell, SortOrder(cell)); break;
                    case 'D': MakeSprite("door", door, cell, SortOrder(cell) - 1); break;
                    case 'K': MakeSprite("door_kitchen", door, cell, SortOrder(cell) - 1); break;
                    case 'V': MakeSprite("vendor", (c % 2 == 0) ? vendorA : vendorB, cell, SortOrder(cell)); break;
                    case 'N':
                        MakeSprite("shadow", shadow, cell, -900);
                        Sprite guest = (c % 3 == 0) ? guestA : (c % 3 == 1 ? vendorA : vendorB);
                        MakeSprite("guest", guest, cell, SortOrder(cell) + 1);
                        break;
                    default:
                        if (Lines.FindGoods(ch) != null)
                        {
                            MakeSprite("shadow", shadow, cell, -900);
                            MakeSprite("stall", stall, cell, SortOrder(cell));
                        }
                        break;
                }
            }
        }

        player.SetCell(spawn);
    }

    GameObject MakeSprite(string name, Sprite sp, Vector2Int cell, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(worldRoot, false);
        go.transform.position = CellToWorld(cell);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sp;
        sr.sortingOrder = order;
        return go;
    }

    public Vector3 CellToWorld(Vector2Int c) => new Vector3(c.x, c.y, 0f);

    public int SortOrder(Vector2Int c) => -c.y * 10;

    public char CharAt(Vector2Int c)
    {
        if (grid == null) return '#';
        if (c.x < 0 || c.x >= COLS) return '#';
        int r = ROWS - 1 - c.y;
        if (r < 0 || r >= ROWS) return '#';
        return grid[r][c.x];
    }

    void SetChar(Vector2Int c, char ch)
    {
        int r = ROWS - 1 - c.y;
        if (r < 0 || r >= ROWS || c.x < 0 || c.x >= COLS) return;
        var arr = grid[r].ToCharArray();
        arr[c.x] = ch;
        grid[r] = new string(arr);
    }

    public bool IsSolid(Vector2Int c)
    {
        char ch = CharAt(c);
        if (ch == '#' || ch == 'S' || ch == 'T' || ch == 'F' || ch == 'C' || ch == 'V' || ch == 'A' || ch == 'N' || ch == 'B' || ch == 'X' || ch == 'P' || ch == 'Y' || ch == 'U' || ch == 'y' || ch == 'Q' || ch == 'L' || ch == 'R' || ch == 'Z' || ch == 'G')
            return true;
        if (ch == 'D' || ch == 'K') return false;      // 两道门都能走
        return Lines.FindGoods(ch) != null;
    }

    public void OnPlayerArrive(Vector2Int c)
    {
        if (busy) return;

        char ch = CharAt(c);

        if (ch == 'D')
        {
            if (room == Room.Alley) StartCoroutine(SwitchRoom(Room.Dining, new Vector2Int(10, 1)));
            else StartCoroutine(SwitchRoom(Room.Alley, new Vector2Int(10, 1)));
        }
        else if (ch == 'K')
        {
            if (room == Room.Kitchen) StartCoroutine(SwitchRoom(Room.Dining, new Vector2Int(6, 9)));
            else StartCoroutine(SwitchRoom(Room.Kitchen, new Vector2Int(6, 1)));
        }
    }

    IEnumerator SwitchRoom(Room target, Vector2Int spawn)
    {
        busy = true;
        yield return StartCoroutine(Fade(1f, 0.22f));

        BuildRoom(target, spawn);

        yield return new WaitForSeconds(0.05f);
        yield return StartCoroutine(Fade(0f, 0.22f));
        busy = false;
    }

    // =====================================================================
    //  重来
    // =====================================================================

    void Restart()
    {
        StopAllCoroutines();
        if (dialogue != null) dialogue.Stop();
        if (cook != null) cook.Stop();
        if (packUI != null) packUI.Stop();
        if (coldUI != null) coldUI.Stop();
        if (signUI != null) signUI.Stop();
        if (finaleUI != null) finaleUI.Stop();
        if (captionRoot != null) captionRoot.gameObject.SetActive(false);
        if (policyRoot != null) policyRoot.gameObject.SetActive(false);

        StopToast();
        if (toastText != null) toastText.text = "";
        if (promptText != null) promptText.text = "";

        busy = false;
        cardOpen = false;
        hasDish = false;
        served = false;
        room = Room.Dining;
        chapter = 1;
        hasWaiter = false;
        hasHostess = false;
        hasChef = false;
        hasPacker = false;
        waiterTimer = 0f;
        hostessTimer = 0f;
        dinePass.Clear();
        deliveryPass.Clear();
        carrying = null;
        passSprites.Clear();
        waiter = null;
        hostess = null;
        chef = null;
        packer = null;
        rider = null;
        if (carrySprite != null) { Destroy(carrySprite); carrySprite = null; }
        money = Lines.StartMoney;
        bowl = null;
        basket.Clear();
        pantry.Clear();

        coins = 0;
        storyDone = false;
        spawnTimer = 2.5f;
        for (int i = 0; i < visits.Length; i++) visits[i] = 0;
        ClearCustomers();
        ResetChapter4Run();
        if (selectRoot != null) selectRoot.gameObject.SetActive(false);

        if (blurImage != null)
        {
            var bc = Color.white;
            bc.a = 0f;
            blurImage.color = bc;
        }
        if (cam != null) cam.orthographicSize = 5.625f;

        captionText.fontSize = 26;
        captionText.alignment = TextAnchor.MiddleCenter;
        captionCite.fontSize = 20;

        if (fadeImage != null) fadeImage.color = new Color(0f, 0f, 0f, 1f);

        BuildRoom(Room.Dining, new Vector2Int(10, 5));
        RefreshHud();
        StartCoroutine(Start());
    }

    // =====================================================================
    //  建 UI
    // =====================================================================

    void SetupCamera()
    {
        cam = Camera.main;
        if (cam == null)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            cam = go.AddComponent<Camera>();
            go.AddComponent<AudioListener>();
        }

        cam.orthographic = true;
        cam.orthographicSize = 5.625f;
        cam.transform.position = new Vector3(9.5f, 5f, -10f);
        cam.transform.rotation = Quaternion.identity;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.06f, 0.05f, 0.05f);
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 50f;
    }

    void SetupEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() != null) return;
        var go = new GameObject("EventSystem");
        go.AddComponent<EventSystem>();
        go.AddComponent<StandaloneInputModule>();
    }

    void SetupCanvas()
    {
        var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.transform.SetParent(transform, false);

        canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
    }

    /// <summary>左上角的外卖单：菜名 + 剩余时间条</summary>
    void BuildOrderHud()
    {
        for (int i = 0; i < 2; i++)
        {
            var row = UIKit.Box(canvas.transform, new Vector2(300, 46), Vector2.zero, new Color(0.10f, 0.09f, 0.08f, 0.86f));
            UIKit.Pin(row, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(300, 46), new Vector2(24, -96 - i * 54));
            orderRows[i] = row;

            var t = UIKit.Label(row, "", 20, new Color(0.95f, 0.92f, 0.84f), TextAnchor.MiddleLeft);
            UIKit.Pin(t.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(280, 24), new Vector2(12, -6));
            orderTexts[i] = t;

            var back = UIKit.Box(row, new Vector2(276, 8), Vector2.zero, new Color(0.28f, 0.24f, 0.20f, 1f));
            UIKit.Pin(back, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(276, 8), new Vector2(12, -32));

            var fill = UIKit.Box(row, new Vector2(276, 8), Vector2.zero, new Color(0.55f, 0.82f, 0.45f, 1f));
            UIKit.Pin(fill, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(276, 8), new Vector2(12, -32));

            var img = fill.GetComponent<Image>();
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = (int)Image.OriginHorizontal.Left;
            img.fillAmount = 1f;
            orderFills[i] = img;

            row.gameObject.SetActive(false);
        }
    }

    void RefreshOrderHud()
    {
        for (int i = 0; i < 2; i++)
        {
            if (orderRows[i] == null) continue;

            bool show = (chapter == 3 || chapter == 4) && i < orders.Count && !storyDone;
            if (orderRows[i].gameObject.activeSelf != show) orderRows[i].gameObject.SetActive(show);
            if (!show) continue;

            var o = orders[i];
            float k = Mathf.Clamp01(o.left / OrderLimit);

            orderTexts[i].text = o.dish + "　" + o.pay + " 元　" + Mathf.CeilToInt(o.left) + "s";
            orderTexts[i].color = o.left < 14f ? new Color(1f, 0.55f, 0.45f) : new Color(0.95f, 0.92f, 0.84f);

            orderFills[i].fillAmount = k;
            orderFills[i].color = Color.Lerp(new Color(0.86f, 0.34f, 0.28f), new Color(0.55f, 0.82f, 0.45f), k);
        }
    }

    void BuildHud()
    {
        for (int i = 0; i < Lines.BasketSize; i++)
        {
            var slot = UIKit.Box(canvas.transform, new Vector2(52, 52), Vector2.zero, new Color(0.96f, 0.91f, 0.78f, 0.16f));
            UIKit.Pin(slot, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(52, 52), new Vector2(24 + i * 58, -24));

            var go = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(canvas.transform, false);
            var rt = (RectTransform)go.transform;
            UIKit.Pin(rt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(44, 44), new Vector2(28 + i * 58, -28));

            var img = go.GetComponent<Image>();
            img.preserveAspect = true;
            img.raycastTarget = false;
            img.color = new Color(1f, 1f, 1f, 0f);
            hudIcons[i] = img;

            var cnt = UIKit.Label(canvas.transform, "", 13, new Color(1f, 0.96f, 0.82f), TextAnchor.UpperLeft);
            UIKit.Pin(cnt.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28, 18), new Vector2(58 + i * 58, -60));
            hudCounts[i] = cnt;
        }

        promptText = UIKit.Label(canvas.transform, "", 20, new Color(1f, 0.97f, 0.90f), TextAnchor.MiddleCenter);
        UIKit.Pin(promptText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(900, 34), new Vector2(0, 160));

        toastText = UIKit.Label(canvas.transform, "", 20, new Color(1f, 0.95f, 0.85f), TextAnchor.MiddleCenter);
        UIKit.Pin(toastText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(1000, 40), new Vector2(0, 160));

        moneyText = UIKit.Label(canvas.transform, "", 20, new Color(0.98f, 0.88f, 0.62f), TextAnchor.UpperRight);
        UIKit.Pin(moneyText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(260, 34), new Vector2(-24, -22));

        piggyText = UIKit.Label(canvas.transform, "", 20, new Color(0.96f, 0.78f, 0.80f), TextAnchor.UpperRight);
        UIKit.Pin(piggyText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(300, 30), new Vector2(-24, -56));
    }

    void BuildDialogueAndCook()
    {
        var dgo = new GameObject("DialogueUI");
        dgo.transform.SetParent(transform, false);
        dialogue = dgo.AddComponent<DialogueUI>();
        dialogue.Build(canvas.transform);

        var cgo = new GameObject("CookUI");
        cgo.transform.SetParent(transform, false);
        cook = cgo.AddComponent<CookUI>();
        cook.Build(canvas.transform);

        var pgo = new GameObject("PackUI");
        pgo.transform.SetParent(transform, false);
        packUI = pgo.AddComponent<PackUI>();
        packUI.Build(canvas.transform);

        var lgo = new GameObject("ColdUI");
        lgo.transform.SetParent(transform, false);
        coldUI = lgo.AddComponent<ColdUI>();
        coldUI.Build(canvas.transform);

        var sgo = new GameObject("SignUI");
        sgo.transform.SetParent(transform, false);
        signUI = sgo.AddComponent<SignUI>();
        signUI.Build(canvas.transform);
    }

    void BuildCards()
    {
        captionRoot = UIKit.Full(canvas.transform, new Color(0.02f, 0.02f, 0.02f, 0.90f));
        captionText = UIKit.Label(captionRoot, "", 30, new Color(0.94f, 0.91f, 0.85f), TextAnchor.MiddleCenter);
        UIKit.Pin(captionText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(960, 240), new Vector2(0, 24));
        captionCite = UIKit.Label(captionRoot, "", 15, new Color(1f, 1f, 1f, 0.55f), TextAnchor.MiddleCenter);
        UIKit.Pin(captionCite.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(960, 40), new Vector2(0, -128));
        captionRoot.gameObject.SetActive(false);

        policyRoot = UIKit.Full(canvas.transform, new Color(0.95f, 0.94f, 0.91f, 1f));
        policyText = UIKit.Label(policyRoot, "", 30, new Color(0.10f, 0.09f, 0.08f), TextAnchor.MiddleCenter);
        UIKit.Pin(policyText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(960, 200), new Vector2(0, 18));
        var ps = policyText.GetComponent<Shadow>();
        if (ps != null) ps.enabled = false;

        policyCite = UIKit.Label(policyRoot, "", 15, new Color(0.36f, 0.34f, 0.31f), TextAnchor.MiddleCenter);
        UIKit.Pin(policyCite.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(960, 40), new Vector2(0, -108));
        var pc = policyCite.GetComponent<Shadow>();
        if (pc != null) pc.enabled = false;

        policyRoot.gameObject.SetActive(false);

        // 卡面由 ShowCard 自己套文本覆盖
        TextOverrides.Ignore(captionText);
        TextOverrides.Ignore(captionCite);
        TextOverrides.Ignore(policyText);
        TextOverrides.Ignore(policyCite);
    }

    void BuildTitle()
    {
        titleRoot = UIKit.Full(canvas.transform, new Color(0.04f, 0.03f, 0.03f, 0.68f));

        var t = UIKit.Label(titleRoot, "食光小馆", 60, new Color(0.98f, 0.91f, 0.74f), TextAnchor.MiddleCenter);
        UIKit.Pin(t.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(900, 100), new Vector2(0, 170));

        UIKit.Box(titleRoot, new Vector2(360, 3), new Vector2(0, 112), new Color(0.72f, 0.30f, 0.24f, 0.9f));

        var sub = UIKit.Label(titleRoot, "第一章 · 开张", 30, new Color(0.93f, 0.79f, 0.55f), TextAnchor.MiddleCenter);
        UIKit.Pin(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(700, 40), new Vector2(0, 74));

        var tag = UIKit.Label(titleRoot, "一碗面，一条巷子，一年四季", 20, new Color(0.86f, 0.81f, 0.71f, 0.92f), TextAnchor.MiddleCenter);
        UIKit.Pin(tag.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(700, 30), new Vector2(0, 26));

        titleHint = UIKit.Label(titleRoot, "按任意键开始", 20, new Color(1f, 0.95f, 0.85f), TextAnchor.MiddleCenter);
        UIKit.Pin(titleHint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(500, 30), new Vector2(0, 120));

        titleRoot.gameObject.SetActive(false);
    }

    void BuildFade()
    {
        fadeImage = UIKit.Full(canvas.transform, new Color(0f, 0f, 0f, 1f)).GetComponent<Image>();
    }

    void BuildFinale()
    {
        var go = new GameObject("FinaleUI");
        go.transform.SetParent(transform, false);
        finaleUI = go.AddComponent<FinaleUI>();
        finaleUI.Build(canvas.transform);
    }

    IEnumerator Fade(float to, float dur)
    {
        if (fadeImage == null) yield break;
        float from = fadeImage.color.a;
        float t = 0f;
        while (t < dur)
        {
            t += Time.deltaTime;
            var c = fadeImage.color;
            c.a = Mathf.Lerp(from, to, Mathf.Clamp01(t / dur));
            fadeImage.color = c;
            yield return null;
        }
        var cc = fadeImage.color;
        cc.a = to;
        fadeImage.color = cc;
    }

    // =====================================================================
    //  HUD / Toast
    // =====================================================================

    void RefreshHud()
    {
        for (int i = 0; i < Lines.BasketSize; i++)
        {
            if (hudIcons[i] == null) continue;

            if (i < basket.Count)
            {
                hudIcons[i].sprite = SpriteFor(basket[i].item);
                hudIcons[i].color = new Color(1f, 1f, 1f, 1f);
                hudCounts[i].text = basket[i].count > 1 ? "×" + basket[i].count : "";
            }
            else
            {
                hudIcons[i].color = new Color(1f, 1f, 1f, 0f);
                hudCounts[i].text = "";
            }
        }

        if (moneyText != null) moneyText.text = "￥" + money;

        if (piggyText != null)
        {
            piggyText.rectTransform.sizeDelta = new Vector2(chapter == 4 ? 540 : 300, 30);
            piggyText.fontSize = chapter == 4 ? 18 : 20;

            if (chapter == 4)
            {
                string s = Chapter4.TableLabel(tablesDone, partiesDone);

                if (parties.Count > 0)
                {
                    var p = parties[0];
                    s += p.anyLeft
                        ? "　桌上 散了"
                        : "　桌上 " + (p.total - p.remaining) + " / " + p.total + " 碗";
                }

                piggyText.text = s;
                piggyText.color = Chapter4GoalMet
                    ? new Color(1f, 0.88f, 0.52f)
                    : new Color(1f, 0.84f, 0.66f);
            }
            else if (chapter == 3)
            {
                piggyText.text = "★ " + rating.ToString("0.0") + "　余额 " + coins + " / " + Goal + "　冰 " + ice;
                piggyText.color = new Color(0.96f, 0.78f, 0.80f);
            }
            else
            {
                piggyText.text = "存钱罐 " + coins + " / " + Goal;
                piggyText.color = new Color(0.96f, 0.78f, 0.80f);
            }
        }
    }

    Sprite SpriteFor(char c)
    {
        switch (c)
        {
            case 'g': return spVeg;
            case 'n': return spNoodle;
            case 'o': return spOnion;
            case 'e': return spEgg;
            case 'm': return spMeat;
            case 'b': return spBean;
            case 'c': return spChili;
            case 'M': return spBeef;
        }
        return spOnion;
    }

    void Toast(string msg)
    {
        if (toastText == null) return;
        StopToast();
        toastCo = StartCoroutine(ToastRoutine(msg));
    }

    void StopToast()
    {
        if (toastCo != null)
        {
            StopCoroutine(toastCo);
            toastCo = null;
        }
    }

    IEnumerator ToastRoutine(string msg)
    {
        toastText.text = msg;
        var c = toastText.color;
        c.a = 1f;
        toastText.color = c;

        yield return new WaitForSeconds(1.4f);

        float a = 1f;
        while (a > 0f)
        {
            a -= Time.deltaTime * 1.6f;
            c.a = Mathf.Clamp01(a);
            toastText.color = c;
            yield return null;
        }

        toastText.text = "";
        toastCo = null;
    }
}
