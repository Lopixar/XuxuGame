using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Guided level: explanations (game paused) mixed with actions the player has to do.
public class Tutorial : MonoBehaviour
{
    private const int Steps = 14;
    // Game speed while the player watches the action.
    private const float WatchSpeed = 0.5f;

    private WaveSpawner spawner;
    private MapGrid map;
    private WaypointPath path;
    private PlayerBase playerBase;
    private CoinWallet wallet;
    private TowerPlacer placer;

    private Transform canvas;
    private GameObject blocker;
    private RectTransform card;
    private TMP_Text cardText;
    private GameObject nextButton;
    private RectTransform frame;
    private RectTransform pointer;
    private RectTransform ghost;
    private Rect? highlight;
    private Vector2? dragTo;
    private bool nextPressed;
    private int step;

    public void Begin(WaveSpawner waveSpawner, MapGrid mapGrid, WaypointPath enemyPath, PlayerBase targetBase)
    {
        spawner = waveSpawner;
        map = mapGrid;
        path = enemyPath;
        playerBase = targetBase;
        wallet = GetComponent<CoinWallet>();
        placer = GetComponent<TowerPlacer>();

        // Overpowered on purpose.
        Tower.CapacityBoost = 0.25f;
        Tower.HealthBoost = 5f;
        Tower.RebelBoost = 0.25f;
        wallet.Grant(899);
        placer.ReserveOnly = false;
        placer.RequiredTower = "";

        BuildUi();
        StartCoroutine(Run());
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
        Tower.CapacityBoost = 1f;
        Tower.HealthBoost = 1f;
        Tower.RebelBoost = 1f;
    }

    private IEnumerator Run()
    {
        // One frame so the shop, the map and the texts are ready.
        yield return null;

        Tower small = ShopTower("Tower_Small");
        Tower medium = ShopTower("Tower_Medium");
        Tower big = ShopTower("Tower_Big");

        yield return Explain("¡Bienvenido!", "Defiende tu <b>base</b>. Si su vida llega a 0, pierdes.\nAquí no puedes perder: ¡tus torres van potenciadas!",
            Around(playerBase.transform.position, 1.2f, 3.2f));
        yield return Explain("Los enemigos", "Salen por aquí y siguen el <color=#a0561a>camino</color> hasta tu base.\nCada uno que llega te quita vida.",
            Around(path.GetPointPosition(0), 1.5f, 1.5f));
        yield return Explain("Monedas y vida", "<color=#c25200>Monedas</color> (abajo izquierda): para comprar y mejorar.\nGanas al matar enemigos y, muy despacio, mientras dura la oleada.",
            new Rect(0f, 0f, 0.15f, 0.2f));
        yield return Explain("Puntuación", "<b>Score = monedas ganadas + 10 por enemigo eliminado - 50 por vida perdida</b>\nEste es tu contador de puntos.",
            new Rect(0.76f, 0.91f, 0.22f, 0.09f));
        yield return Explain("Oleadas", "Arriba ves el número de oleada y su <b>tiempo restante</b>.\nEntre oleadas aparece la cuenta atrás de la siguiente.",
            new Rect(0.02f, 0.91f, 0.68f, 0.09f));
        yield return Explain("Las torres", "<color=#c25200>Small</color>: rápida, 1 objetivo, poco daño.\n<color=#a0561a>Medium</color>: hasta 3 objetivos, daño moderado.\n<color=#8a2f12>Big</color>: golpe fuerte a un grande, o área lenta a los pequeños.",
            new Rect(0.15f, 0f, 0.7f, 0.2f));

        // Place the first tower.
        Vector3Int cell = BestCell(small);
        Vector3 spot = map.GetAreaCenter(cell, 1, 1);
        Allow(small, cell);
        dragTo = Viewport(spot);
        yield return Do("Coloca tu torre", "<b>Arrastra la torre Small</b> desde la tienda hasta el cuadro amarillo.\nEl círculo que verás es su alcance.",
            Around(spot, 1f, 1f), () => TowerAt(cell) != null, true);
        dragTo = null;
        placer.RequiredTower = "";
        Tower mine = TowerAt(cell);

        mine.SetRangeVisible(true);
        yield return Explain("Alcance", "Solo ataca a los enemigos que entran en su <b>círculo</b>.\nPon las torres donde el camino pase más tiempo dentro.",
            Around(spot, small.GetRange() * 2f, small.GetRange() * 2f));
        mine.SetRangeVisible(false);

        spawner.SpawnForTutorial(1);
        yield return Do("¡Mira!", "Cada golpe que no mata <b>parte al enemigo</b>: un trozo queda en el suelo.\nAl morir, la torre se lo come.",
            null, () => Enemy.Alive.Count == 0, false);
        yield return Feed(mine);

        yield return Explain("Empachamiento", "La barra verde y naranja indica cuánto ha comido: sube tanto como la vida del enemigo.\nLlena = <b>empachada</b>: deja de atacar. ¡La flecha indica que puede mejorar!",
            Around(spot, 1.2f, 1.8f));

        yield return Do("Sube de nivel", "<b>Haz clic en la torre</b> y pulsa <b>Upgrade</b>.\nCuesta monedas, la vacía y mejora daño, alcance, vida, velocidad y capacidad.",
            Around(spot, 1.2f, 1.8f), () => mine.Level > 1, true);

        yield return Explain("Nivel 2", "El cuadradito dorado es su nivel. Ahora tiene que <b>volver a empacharse</b>\nantes de que acabe la oleada.",
            Around(spot, 1.2f, 1.8f));
        yield return Feed(mine);

        // A tower that never ate, to show the rebellion.
        Vector3Int hungryCell = FarCell();
        Tower hungry = Instantiate(medium);
        hungry.name = medium.name;
        hungry.transform.position = map.GetAreaCenter(hungryCell, 1, 1);
        map.OccupyArea(hungryCell, 1, 1);
        hungry.MarkAsPlaced(hungryCell);
        yield return Explain("Torre hambrienta", "Esta Medium no ha comido nada.\nCuando acabe la oleada, <color=#b3261e>las torres sin empachar se rebelan</color>.",
            Around(hungry.transform.position, 1.2f, 1.6f));

        spawner.StoreOrRebel();
        placer.ReserveOnly = true;
        yield return Explain("¡Fin de la oleada!", "La hambrienta ahora es <color=#b3261e>enemiga</color>: va a tu base y ataca a las torres que encuentre.\nTu torre empachada está guardada, con su nivel.",
            Around(hungry.transform.position, 1.2f, 1.6f));

        Vector3Int guardCell = CellNear(Vector3.MoveTowards(hungry.transform.position, playerBase.transform.position, 0.9f));
        Vector3 guardSpot = map.GetAreaCenter(guardCell, 1, 1);
        Allow(small, guardCell);
        dragTo = Viewport(guardSpot);
        yield return Do("Recolócala gratis", "Entre oleadas <b>solo</b> puedes poner las torres empachadas (FREE), en cualquier sitio.\nArrástrala al cuadro para frenar a la rebelde.",
            Around(guardSpot, 1f, 1f), () => TowerAt(guardCell) != null, true);
        dragTo = null;
        placer.RequiredTower = "";

        yield return Do("¡Pelea de torres!", "Las torres se enfrentan entre sí. La barra roja es la vida.\nSi destruyen una torre tuya, la pierdes para siempre.",
            null, () => Enemy.Alive.Count == 0, false);

        // Grand finale with the big tower.
        placer.ReserveOnly = false;
        Vector3Int bigCell = BestCell(big);
        Vector3 bigSpot = map.GetAreaCenter(bigCell, 2, 2);
        Allow(big, bigCell);
        dragTo = Viewport(bigSpot);
        yield return Do("El arma final", "<b>Arrastra la torre Big</b> al cuadro.\nOcupa 2x2 y da prioridad a los enemigos grandes.",
            Around(bigSpot, 2f, 2f), () => TowerAt(bigCell) != null, true);
        dragTo = null;
        placer.RequiredTower = "";

        Tower.CapacityBoost = 5f;
        bool allSpawned = false;
        StartCoroutine(FinalWave(() => allSpawned = true));
        yield return Do("¡Arrasa!", "Mira cómo acaban tus torres con la última tanda.",
            null, () => allSpawned && Enemy.Alive.Count == 0, false);

        step = Steps - 1;
        GameAudio.StopMusic();
        GameAudio.Play("victory");
        yield return Explain("¡VICTORIA!", "Ya lo sabes todo: coloca, alimenta, mejora y no dejes torres con hambre.\nPulsa Siguiente para elegir nivel.", null);
        LevelMenu.Reload(-1);
    }

    // Keeps sending heavy enemies until the tower is full.
    private IEnumerator Feed(Tower tower)
    {
        Show("¡A comer!", "Un poco más hasta que se empache...", null, false, false);
        yield return new WaitForSeconds(0.8f);

        while (!tower.IsFull())
        {
            if (Enemy.Alive.Count == 0)
            {
                spawner.SpawnForTutorial(1);
            }
            yield return null;
        }

        yield return new WaitForSeconds(1.5f);
    }

    private IEnumerator FinalWave(Action finished)
    {
        // Wait until the player has read the card and the game runs.
        yield return new WaitUntil(() => Time.timeScale > 0f);

        for (int i = 0; i < 12; i++)
        {
            spawner.SpawnForTutorial(i % 3);
            yield return new WaitForSeconds(0.9f);
        }

        finished();
    }

    private IEnumerator Explain(string title, string body, Rect? area)
    {
        step++;
        Show(title, body, area, true, true);
        nextPressed = false;
        yield return new WaitUntil(() => nextPressed);
    }

    private IEnumerator Do(string title, string body, Rect? area, Func<bool> done, bool paused)
    {
        step++;

        // Before any action starts, give time to read with the game paused.
        if (!paused)
        {
            Show(title, body, area, true, true);
            nextPressed = false;
            yield return new WaitUntil(() => nextPressed);
        }

        Show(title, body, area, paused, false);
        yield return new WaitUntil(done);

        if (!paused)
        {
            // Let the player see the result before pausing.
            yield return new WaitForSeconds(1.5f);
        }
    }

    private void Show(string title, string body, Rect? area, bool paused, bool explanation)
    {
        Time.timeScale = paused ? 0f : WatchSpeed;
        highlight = area;
        blocker.SetActive(explanation);
        nextButton.SetActive(explanation);
        cardText.text = "<size=60%>Paso " + step + " / " + Steps + "</size>\n<size=125%><color=#c25200>" + title + "</color></size>\n" + body;

        PlaceCard(area, explanation);
    }

    // Puts the card where it covers as little as possible of what the player has to see:
    // the highlighted area with its arrow, and the towers on the map.
    private void PlaceCard(Rect? area, bool explanation)
    {
        const float width = 0.44f;
        float height = explanation ? 0.27f : 0.22f;

        // Between the shop (below) and the wave and score signs (above).
        const float bottom = 0.22f;
        float top = 0.9f - height;
        float middle = (bottom + top) * 0.5f;
        const float left = 0.01f;
        const float center = 0.5f - width * 0.5f;
        const float right = 0.99f - width;

        // In order of preference.
        Vector2[] places =
        {
            new Vector2(center, top), new Vector2(right, top), new Vector2(left, top),
            new Vector2(center, bottom), new Vector2(right, bottom), new Vector2(left, bottom),
            new Vector2(right, middle), new Vector2(left, middle)
        };

        Vector2 best = places[0];
        float bestCovered = float.MaxValue;
        foreach (Vector2 place in places)
        {
            Rect spot = new Rect(place.x, place.y, width, height);
            float covered = 0f;

            if (area.HasValue)
            {
                // Some room around the frame, plus the arrow above or below it.
                Rect a = area.Value;
                bool arrowBelow = a.yMax > 0.85f;
                Rect keep = Rect.MinMaxRect(a.xMin - 0.02f, a.yMin - (arrowBelow ? 0.1f : 0.02f),
                    a.xMax + 0.02f, a.yMax + (arrowBelow ? 0.02f : 0.1f));
                // What is being explained matters more than the other towers.
                covered += Overlap(spot, keep) * 10f;
            }

            foreach (Tower tower in Tower.Placed)
            {
                float size = tower.GetSize();
                covered += Overlap(spot, Around(tower.transform.position, size, size + 0.6f));
            }

            if (covered < bestCovered)
            {
                bestCovered = covered;
                best = place;
            }
        }

        card.anchorMin = best;
        card.anchorMax = best + new Vector2(width, height);
    }

    private static float Overlap(Rect a, Rect b)
    {
        float x = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin);
        float y = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
        return x > 0f && y > 0f ? x * y : 0f;
    }

    private void Update()
    {
        if (frame == null)
        {
            return;
        }

        // The base never dies in the tutorial.
        if (playerBase.GetCurrentHealth() < playerBase.GetMaxHealth())
        {
            playerBase.SetCurrentHealth(playerBase.GetMaxHealth());
        }

        spawner.ShowTutorialHud();

        frame.gameObject.SetActive(highlight.HasValue);
        pointer.gameObject.SetActive(highlight.HasValue);
        if (highlight.HasValue)
        {
            Rect area = highlight.Value;
            float pulse = 0.006f + Mathf.Sin(Time.unscaledTime * 6f) * 0.004f;
            frame.anchorMin = new Vector2(area.x - pulse, area.y - pulse);
            frame.anchorMax = new Vector2(area.x + area.width + pulse, area.y + area.height + pulse);

            // Bouncing arrow above the frame, or below it near the top of the screen.
            bool below = area.y + area.height > 0.85f;
            float bounce = 0.04f + Mathf.Sin(Time.unscaledTime * 5f) * 0.012f;
            Vector2 at = new Vector2(area.center.x, below ? area.y - bounce : area.y + area.height + bounce);
            pointer.anchorMin = at;
            pointer.anchorMax = at;
            pointer.localRotation = Quaternion.Euler(0f, 0f, below ? 180f : 0f);
        }

        // A square travels from the shop to the target, showing how to drag.
        ghost.gameObject.SetActive(dragTo.HasValue);
        if (dragTo.HasValue)
        {
            Vector2 at = Vector2.Lerp(new Vector2(0.5f, 0.1f), dragTo.Value, Mathf.Repeat(Time.unscaledTime * 0.6f, 1f));
            ghost.anchorMin = at;
            ghost.anchorMax = at;
        }
    }

    private void Allow(Tower tower, Vector3Int cell)
    {
        placer.RequiredTower = tower.name;
        Image drawing = ghost.GetComponent<Image>();
        drawing.sprite = ShopButton.Portrait(tower);
        drawing.preserveAspect = true;
        ghost.sizeDelta = new Vector2(100f, 100f);
        placer.RequiredCell = cell;
    }

    private static Tower ShopTower(string prefabName)
    {
        foreach (ShopButton button in FindObjectsByType<ShopButton>(FindObjectsSortMode.None))
        {
            if (button.TowerPrefab != null && button.TowerPrefab.name == prefabName)
            {
                return button.TowerPrefab;
            }
        }

        Debug.LogError("Tutorial: no shop button with " + prefabName);
        return null;
    }

    private static Tower TowerAt(Vector3Int cell)
    {
        return Tower.Placed.Find(t => t.GetStartCell() == cell);
    }

    // Free grass that covers a lot of road, as close to the entrance as possible.
    private Vector3Int BestCell(Tower tower)
    {
        int size = tower.GetSize();
        return Search(size, true, center =>
        {
            float walked = 0f;
            float first = -1f;
            float covered = 0f;
            for (int i = 1; i < path.GetPointCount(); i++)
            {
                Vector3 from = path.GetPointPosition(i - 1);
                Vector3 to = path.GetPointPosition(i);
                float length = Vector3.Distance(from, to);
                for (float d = 0f; d < length; d += 0.25f, walked += 0.25f)
                {
                    if (Vector3.Distance(center, Vector3.Lerp(from, to, d / length)) <= tower.GetRange())
                    {
                        covered += 0.25f;
                        if (first < 0f)
                        {
                            first = walked;
                        }
                    }
                }
            }
            return covered - Mathf.Max(0f, first) * 0.15f - Mathf.Max(0f, center.y - 2f) * 3f;
        });
    }

    private Vector3Int FarCell()
    {
        return Search(1, true, center => Vector3.Distance(center, playerBase.transform.position) - Mathf.Max(0f, center.y - 2f) * 10f);
    }

    private Vector3Int CellNear(Vector3 point)
    {
        return Search(1, false, center => -Vector3.Distance(center, point));
    }

    private Vector3Int Search(int size, bool grassOnly, Func<Vector3, float> rate)
    {
        Vector3Int best = Vector3Int.zero;
        float bestRate = float.MinValue;

        for (int x = -20; x <= 20; x++)
        {
            for (int y = -12; y <= 12; y++)
            {
                Vector3Int cell = new Vector3Int(x, y, 0);
                bool free = grassOnly ? map.IsAreaFreeGrass(cell, size, size) : map.IsAreaFree(cell, size, size);
                if (!free)
                {
                    continue;
                }

                float value = rate(map.GetAreaCenter(cell, size, size));
                if (value > bestRate)
                {
                    bestRate = value;
                    best = cell;
                }
            }
        }

        return best;
    }

    private static Vector2 Viewport(Vector3 world)
    {
        return Camera.main.WorldToViewportPoint(world);
    }

    // A screen area around a point of the map, with its size in tiles.
    private static Rect Around(Vector3 center, float width, float height)
    {
        Vector3 half = new Vector3(width * 0.5f, height * 0.5f, 0f);
        Vector2 min = Viewport(center - half);
        Vector2 max = Viewport(center + half);
        return new Rect(min.x, min.y, max.x - min.x, max.y - min.y);
    }

    private void BuildUi()
    {
        GameObject go = new GameObject("TutorialUi", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas root = go.GetComponent<Canvas>();
        root.renderMode = RenderMode.ScreenSpaceOverlay;
        root.sortingOrder = 30;
        CanvasScaler scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvas = go.transform;

        // Invisible: stops clicks on the game while something is being explained.
        blocker = Box("Blocker", canvas, Vector2.zero, Vector2.one, new Color(0f, 0f, 0f, 0.15f), true).gameObject;

        Color yellow = new Color(1f, 0.85f, 0.1f);
        frame = LevelMenu.NewRect("Frame", canvas, Vector2.zero, Vector2.zero);
        Edge(new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(8f, 8f), yellow);
        Edge(new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(8f, 8f), yellow);
        Edge(new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(8f, 8f), yellow);
        Edge(new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(8f, 8f), yellow);

        pointer = LevelMenu.NewRect("Pointer", canvas, Vector2.zero, Vector2.zero);
        Stroke(new Vector2(0f, 18f), new Vector2(14f, 46f), 0f, yellow);
        Stroke(new Vector2(-13f, -8f), new Vector2(14f, 42f), 45f, yellow);
        Stroke(new Vector2(13f, -8f), new Vector2(14f, 42f), -45f, yellow);

        ghost = Box("Ghost", canvas, Vector2.zero, Vector2.zero, new Color(1f, 1f, 1f, 0.75f), false);
        ghost.sizeDelta = new Vector2(50f, 50f);

        card = Box("Card", canvas, Vector2.zero, Vector2.one, Color.white, true);
        UiStyle.Skin(card.GetComponent<Image>(), "panel");
        RectTransform textRect = LevelMenu.NewRect("Text", card, new Vector2(0.05f, 0.25f), new Vector2(0.95f, 0.93f));
        cardText = LevelMenu.CreateLabel(textRect, "", 30f);
        UiStyle.Body(cardText);
        UiStyle.Fit(cardText, 30f);

        nextButton = CardButton("Siguiente", 0.62f, 0.95f, "button", () => nextPressed = true);
        CardButton("Salir del tutorial", 0.05f, 0.44f, "wood", () => LevelMenu.Reload(-1));
    }

    private GameObject CardButton(string label, float left, float right, string skin, Action onClick)
    {
        RectTransform rect = Box(label, card, new Vector2(left, 0.04f), new Vector2(right, 0.22f), Color.white, true);
        UiStyle.Skin(rect.GetComponent<Image>(), skin, 3f);
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = rect.GetComponent<Image>();
        button.onClick.AddListener(() => onClick());
        UiSound.Add(button);
        LevelMenu.CreateLabel(LevelMenu.NewRect("Label", rect, Vector2.zero, Vector2.one), label, 28f);
        return rect.gameObject;
    }

    private void Edge(Vector2 min, Vector2 max, Vector2 thickness, Color color)
    {
        Box("Edge", frame, min, max, color, false).sizeDelta = thickness;
    }

    private void Stroke(Vector2 position, Vector2 size, float angle, Color color)
    {
        RectTransform rect = Box("Stroke", pointer, Vector2.zero, Vector2.zero, color, false);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        rect.localRotation = Quaternion.Euler(0f, 0f, angle);
    }

    private static RectTransform Box(string name, Transform parent, Vector2 min, Vector2 max, Color color, bool blocksClicks)
    {
        RectTransform rect = LevelMenu.NewRect(name, parent, min, max);
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = blocksClicks;
        return rect;
    }
}
