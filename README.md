# XuxoGame - map, base, shop and towers

This README explains the part of the project on the `AdrianBranch` branch: the map, the road, the player base, the UI and placing towers from the shop. It is meant to help with the merge and with replacing the placeholder graphics.

All gameplay values described below are fields visible in the Inspector. Change them in the Inspector, not in the code. The value written in the script is only the default for new objects. Objects that already exist in the scene or in a prefab keep their own saved value.

Scene: `Assets/Scenes/GameScene.unity`

![alt text](/docs/images/image.png)

## Map

The map is 16 x 8 tiles. Every tile is either grass or road.

- The xuixos walk along the road.
- Towers can be placed only on grass.

The map is a Tilemap painted with two tiles:

```
Assets/Tiles/GrassTile.asset
Assets/Tiles/RoadTile.asset
Palette: Assets/Tiles/MapPallete.prefab
Scene object: Grid > MapTilemap
```

 ![alt text](/docs/images/image-2.png)

The script `MapGrid` (on the `Grid` object) recognizes grass and road by the Tile asset, not by its color. To change how the tiles look, change the sprite inside `GrassTile` / `RoadTile`. The logic will keep working.

```
Hierarchy: Grid
Inspector: MapGrid
  Tilemap     -> MapTilemap
  Grass Tile  -> GrassTile
  Road Tile   -> RoadTile
  Player Base -> PlayerBase
```

![alt text](/docs/images/image-16.png)

### Background

The rest of the screen, outside the map, is filled with a dark green background. It is the background color of the camera. It is useful on screens with a different aspect ratio, for example tablets, where there is extra space around the map. It is intentionally different from the grass, so it is clear where the map ends. You can put a background image there later.
![alt text](/docs/images/image-3.png)

```
Hierarchy: Main Camera
Inspector: Camera > Background   (currently #1E3A1E)
```

The script `CameraFitter` on `Main Camera` sets the zoom and position of the camera in Play Mode, so the whole map is always visible above the shop, on phones and on tablets.

```
Hierarchy: Main Camera
Inspector: CameraFitter
  Map Width            = 16
  Map Height           = 8
  Margin               = 0
  Shop Height Fraction = 0.2   (part of the screen covered by the shop)
  (so 0.2 means the bottom 20% of screen is for shop)
```

## Road and waypoints

Current road (tile coordinates, x from 0 to 15, y from 0 to 7):

```
(0,5) -> (3,5) -> (3,1) -> (7,1) -> (7,6) -> (11,6) -> (11,2) -> (15,2)
```

The xuixos should follow the waypoints. They are empty GameObjects under the `Waypoints` object, in order from the start of the road to the base:

```
Hierarchy: Waypoints
  Start, W1, W2, W3, W4, W5, W6, End
```

![alt text](/docs/images/image-4.png)

`End` is the left edge of the base, the place where a xuixo stops and attacks the base.

The script `WaypointPath` on the `Waypoints` object holds the points in order and draws the path as a cyan line in the Scene view. To read the points from code:

```csharp
int count = waypointPath.GetPointCount();
Vector3 position = waypointPath.GetPointPosition(index);
```

![alt text](/docs/images/image-5.png)

### Changing the road

If the road layout does not fit your design, you can change it:

1. Open `Window > 2D > Tile Palette`, select `MapPallete` and paint the new road with `RoadTile` and the rest with `GrassTile`.
2. Move the waypoints (`Start`, `W1`, `W2`, ... `End`) in the Scene view so they follow the new road. Every corner of the road needs one waypoint.
3. If you add or remove waypoints, update the list in the Inspector:

```
Hierarchy: Waypoints
Inspector: WaypointPath > Points   (order: Start, W1, W2, ..., End)
```

4. Move `PlayerBase` to the new end of the road.

## Player base

At the end of the road there is the base, `PlayerBase`. It is 1 x 3 tiles, so it looks like a big and important structure. If another size is better for you, you can change it. The tiles covered by the base are blocked for towers, and this is calculated from the size field, not from the sprite.

```
Prefab: Assets/Prefabs/PlayerBase.prefab
Inspector: PlayerBase
  Max Health    = 20
  Size In Tiles = (1, 3)
  Health Text   -> HealthPanel text (set on the scene instance)
  Text Prefix   = "HP<br>"
```

If you change `Size In Tiles`, also change the scale of the `Visual` child so the graphic matches.

Methods for the rest of the game logic (taking damage, game over):

```csharp
int max = playerBase.GetMaxHealth();
int current = playerBase.GetCurrentHealth();
playerBase.SetCurrentHealth(current - damage);
```

`SetCurrentHealth` keeps the value between 0 and max health and updates the HP text.

![alt text](/docs/images/image-6.png)

## Visual layer

The towers, the base and everything else I made have a child object called `Visual` with a `SpriteRenderer`. The scripts are on the parent object and do not depend on `Visual`. To use the final graphics, replace the sprite in `Visual` (or the whole `Visual` child) and the logic will not break.

```
Tower_Small
  Visual            (SpriteRenderer, the look of the tower)
  RangeIndicator    (circle that shows the range while dragging)
```

The range circle `RangeIndicator` is a separate child, independent from the look of the tower. Do not remove it, the `Tower` script uses it.

![alt text](/docs/images/image-7.png)

## UI

The UI is in the Canvas `GameUI`.

- Bottom center: the shop with the towers. Each button shows the tower name, an icon and the cost.
- Bottom left: current coins.
- Bottom right: HP of the base.

![alt text](/docs/images/image-8.png)

### Coins

The script `CoinWallet` is on the `GameManager` object. The starting value is 999 for testing, change it for the final game.

```
Hierarchy: GameManager
Inspector: CoinWallet
  Starting Coins = 999
  Coins Text     -> CoinsPanel text
  Text Prefix    = "Coins<br>"
```

Methods for rewards and other logic:

```csharp
coinWallet.Add(amount);
bool enough = coinWallet.CanAfford(cost);
coinWallet.Spend(cost);
```

### Shop buttons

The buttons `ShopButton_Small`, `ShopButton_Medium` and `ShopButton_Big` are instances of the prefab `Assets/Prefabs/ShopButton.prefab`. The name and the cost on a button are taken from the tower prefab, so you do not type them on the button. The icon is a separate `Image` called `Icon`, so it can be replaced.

```
Hierarchy: GameUI > ShopPanel > ShopButton_Small
Inspector: ShopButton
  Tower Prefab   -> Tower_Small
  Tower Placer   -> GameManager
  Disabled Alpha = 0.4   (how grey the button is when there are not enough coins)
```

When the player does not have enough coins, the button is greyed out and cannot be dragged.

![alt text](/docs/images/image-9.png)


## Towers

There are 3 towers. The last one is 2 x 2 instead of 1 x 1, to show that it is the most expensive one. It also takes more space, which makes the game a bit harder.

| Prefab | Color | Cost | Range (tiles, radius) | Size |
|---|---|---|---|---|
| `Tower_Small` | red | 50 | 1.5 | 1 x 1 |
| `Tower_Medium` | blue | 100 | 2 | 1 x 1 |
| `Tower_Big` | purple | 150 | 3 | 2 x 2 |

```
Prefabs: Assets/Prefabs/Tower_Small.prefab, Tower_Medium.prefab, Tower_Big.prefab
Inspector: Tower
  Display Name    = "Small"
  Cost            = 50
  Range           = 1.5
  Size            = 1      (1 or 2)
  Range Indicator -> RangeIndicator
```

Methods for shooting logic:

```csharp
float range = tower.GetRange();
bool placed = tower.IsPlaced();
```

The range is the radius from the center of the tower. For the 2 x 2 tower it is measured from the center of the 4 tiles. Placed towers are put under the `PlacedTowers` object in the Hierarchy.

![alt text](/docs/images/image-12.png)

## Placing towers

During the game:

1. Drag a tower with your finger from the shop to the map.
2. The range of the tower is shown while dragging. The tower snaps to the grid.
3. The color of the range shows if the place is allowed: white means allowed, red means not allowed.
4. Release the finger. If the place is allowed, the tower is placed and the coins are taken. If not, the purchase is cancelled and no coins are taken, and a message is shown.

A tower cannot be placed on the road, on the base or on another tower. A placed tower cannot be moved, sold or removed.

The 2 x 2 tower uses the grid corner closest to the finger as its center, and all 4 tiles must be free grass.

The script `TowerPlacer` on `GameManager` does this:

```
Hierarchy: GameManager
Inspector: TowerPlacer
  Map Grid               -> Grid
  Coin Wallet            -> GameManager
  World Camera           -> Main Camera
  Player Message         -> MessageText
  Placed Towers Parent   -> PlacedTowers
  Valid Range Color      = white, alpha 0.25
  Invalid Range Color    = red, alpha 0.35
  Invalid Place Message  = "Towers can only be placed on free grass"
  Not Enough Coins Message = "Not enough coins"
```

The message is shown by `PlayerMessage` on the `MessageText` object for `Display Seconds = 2`.

![alt text](/docs/images/image-14.png)

![alt text](/docs/images/image-13.png)

![alt text](/docs/images/image-15.png)

## Scripts

All scripts are in `Assets/Scripts/`:

| Script | Object | What it does |
|---|---|---|
| `CameraFitter` | Main Camera | Fits the camera so the whole map is above the shop |
| `MapGrid` | Grid | Grass and road check, occupied tiles, world and tile conversion |
| `WaypointPath` | Waypoints | Ordered road points for the xuixos |
| `PlayerBase` | PlayerBase | Base HP, HP text, tiles taken by the base |
| `CoinWallet` | GameManager | Coins and coins text |
| `Tower` | Tower prefabs | Tower values and range circle |
| `ShopButton` | Shop buttons | Shows a tower in the shop, starts the drag |
| `TowerPlacer` | GameManager | Preview, snapping, validation and placing of towers |
| `PlayerMessage` | MessageText | Short messages for the player |

If a reference is missing in the Inspector, the script writes an error in the Console with the name of the missing field.

## Do not delete

These files in `Assets/` come from the Unity template and are referenced by the Project Settings. Do not delete or move them:

```
Assets/DefaultVolumeProfile.asset
Assets/InputSystem_Actions.inputactions
Assets/UniversalRenderPipelineGlobalSettings.asset
```
