# 贴图替换清单

把 PNG 丢进 `Assets/Resources/art/`，文件名对上下表，游戏立刻换皮。
**没有丢的部分继续用程序画的图，不会缺图、不会崩。**

导入设置会自动处理（PPU 16、Point 过滤、不压缩、不生成 Mipmap），不需要手动调。

## 尺寸

建议 **16×16**。任何尺寸都能用，但 PPU 固定为 16，所以 32×32 的图会占 2×2 格。
地板、墙、桌面这类**要平铺**的图，四边必须能接上。

## 清单

### 地块（要能平铺）

| 文件名 | 尺寸 | 替换 |
|---|---|---|
| `tile_floor_wood.png` | 16×16 | 餐厅木地板 |
| `tile_floor_stone.png` | 16×16 | 巷子石板地 |
| `tile_wall.png` | 16×16 | 青砖墙 |

### 家具

| 文件名 | 尺寸 | 替换 |
|---|---|---|
| `obj_table.png` | 16×16 | 桌子（2×2 拼合，四边接得上） |
| `obj_chair.png` | 16×16 | 凳子 |
| `obj_stove.png` | 16×16 | 灶台 |
| `obj_counter.png` | 16×16 | 前台 / 案台 |
| `obj_door.png` | 16×16 | 格子门 |
| `obj_board.png` | 16×16 | 配方板（墙上那块） |
| `obj_stall.png` | 16×16 | 菜摊 |
| `obj_piggy.png` | 16×16 | 存钱罐 |
| `obj_piggy_broken.png` | 16×16 | 砸开的存钱罐 |
| `obj_bowl.png` | 16×16 | 一碗面 |
| `obj_bowl_empty.png` | 16×16 | 空碗 |

### 人物（朝下 / 朝上 / 朝右）

| 文件名 | 尺寸 | 替换 |
|---|---|---|
| `actor_player_down.png` | 16×16 | 主角正面 |
| `actor_player_up.png` | 16×16 | 主角背面 |
| `actor_player_side.png` | 16×16 | 主角侧面（朝右，向左会自动镜像） |
| `actor_npc.png` | 16×16 | 客人 A |
| `actor_vendor_a.png` | 16×16 | 客人 B / 商贩 A |
| `actor_vendor_b.png` | 16×16 | 客人 C / 商贩 B |

### 食材

| 文件名 | 尺寸 | 替换 |
|---|---|---|
| `item_veg.png` | 16×16 | 青菜 |
| `item_noodle.png` | 16×16 | 面 |
| `item_onion.png` | 16×16 | 葱 |
| `item_egg.png` | 16×16 | 鸡蛋 |
| `item_meat.png` | 16×16 | 肉 |

### 装饰（挂在墙上，背景透明）

| 文件名 | 尺寸 | 替换 |
|---|---|---|
| `decor_lantern.png` | 16×16 | 红灯笼 |
| `decor_window.png` | 16×16 | 格子窗 |
| `decor_fu.png` | 16×16 | 福字 |
| `decor_steamer.png` | 16×16 | 蒸笼 |
| `decor_chili.png` | 16×16 | 辣椒串 |
| `decor_jar.png` | 16×16 | 腌菜坛 |

### 特效

| 文件名 | 尺寸 | 替换 |
|---|---|---|
| `fx_shadow.png` | 16×16 | 家具下的软影（半透明） |
| `fx_marker.png` | 16×16 | 交互箭头 |

## 优先级建议

要最快看出效果，先换这 8 张：

```
tile_floor_wood.png
tile_wall.png
obj_table.png
obj_chair.png
actor_player_down.png
obj_stove.png
decor_lantern.png
item_veg.png
```

这八张占画面面积最大，换完气质就变了。

## 撤掉

删掉 PNG 就自动回落到程序图。想全部回落，把 `Assets/Resources/art/` 清空即可。

## 版权

这里只负责“怎么接”。贴图本身请确认你有使用授权，并在 `CREDITS.md` 里写清楚：
文件名、作者、来源、授权方式。商用和宣传用途，授权最好留书面记录。
