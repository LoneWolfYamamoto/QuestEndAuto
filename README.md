# Quest End Auto (QuestEndAuto) 1.1.2

Goes through the screens after a quest without button presses: the reward pages, zenny and research points, the HR / MR gauges and more. Rewards are sent to the item box all at once only when the mod has checked that everything fits. By default, items that do not fit are sold at the game's price (`SellOverflow`).

## What it does

- Goes through the reward screen after a quest without you pressing a button. On each page it does what your own button press would do, so you get every reward in the usual order.
- Item rewards, Palico rewards and appraisal results: "Send all to the item box" is used only when the mod has checked that everything left on the page fits into the item box. Items that do not fit are sold by `SellOverflow` (below).
- Zenny, research point, HR / MR gauge and notice screens: the final wait of each screen ends at once, and the gauges fill to their final value in one step. The result list and the contribution page are moved on as well.
- If you choose to sell something yourself, it waits until you have answered the question.
- `SellOverflow` (default `true`): items that do not fit into the item box are sold at the game's price, so the screen goes on even when a stack is full. On a page where some items fit, the items that fit go to the item box first, without the game's message about items that could not be sent. Only items that fit nowhere are sold. With `false`, a page where anything might not fit is left to you.

## Requirements

- Monster Hunter: World: Iceborne (PC / Steam), game version 15.23 (build 421810).
- SharpPluginLoader 2.0.0 (https://github.com/Fexty12573/SharpPluginLoader) and the .NET 8 runtime. With another version of SharpPluginLoader some features may switch themselves off.

## Installation

1. Install SharpPluginLoader 2.0.0 first.
2. Extract the zip into the game folder (the folder that contains `MonsterHunterWorld.exe`), so that `nativePC\plugins\CSharp\QuestEndAuto\QuestEndAuto.dll` exists.
3. The config file `nativePC\plugins\CSharp\QuestEndAuto\QuestEndAuto.json` is created on the first start. Edit it while the game is closed.

## Usage

Install it and it works. No key is needed.

Turn the mod on or off with `Enabled` in `QuestEndAuto.json` (default `true`).

- `F5` opens the settings menu: switch the mod on or off during play, and choose which screens it handles: sending rewards to the box (`SendAllToBox`), selling what does not fit (`SellOverflow`), and skipping the result screens (one box for `SkipMoneyScreens`, `FastForwardGauges` and `SkipContribution`).

## Settings

| Setting | Default | Description |
|---|---|---|
| `Name` | `"QuestEndAuto"` | Plugin name used by SharpPluginLoader. Do not change. |
| `Version` | `"1"` | SharpPluginLoader's config-format field, not the mod version. Do not change. |
| `Enabled` | `true` | `false`: the mod does nothing. |
| `SendAllToBox` | `true` | Send item rewards, Palico rewards and appraisal results to the item box when everything fits. `false`: these pages are left to you. |
| `SellOverflow` | `true` | `true`: items that do not fit into the item box are sold at the game's price (zenny stops at the game's limit of 99,999,999, as when you sell yourself). Works only while `SendAllToBox` is `true`. The page is still left to you when it has an item the game keeps elsewhere or an item with no sell price, or when a prompt or message opens on the page before the mod acts (for example your own sell prompt, also if you answer No). `false`: a page where anything might not fit is always left to you. |
| `SkipMoneyScreens` | `true` | End the final wait of the zenny, research point, gauge and notice screens, and move on from the result list. |
| `SkipContribution` | `true` | Move on from the contribution page. |
| `FastForwardGauges` | `true` | Fill the HR / MR gauges to their final value at once. Rank-up animations still play. |
| `StableFrames` | `12` | Frames a page must stay unchanged before the mod acts. Allowed: 1-600; a value outside is set to the nearest limit. |
| `StableMs` | `200` | Milliseconds to wait on top of `StableFrames`. Allowed: 0-10000; a value outside is set to the nearest limit. |
| `WriteLog` | `false` | `true`: write a detailed log to `nativePC\plugins\CSharp\QuestEndAuto\logs\`. A new file is made at every start; old files are not deleted. |

## Settings menu (F5)

- Press `F5` in the game to open the settings menu. It is built into this mod, so there is nothing else to download.
- The menu lists all SharpPluginLoader mods you have installed. Most mods by LoneWolfYamamoto can be switched on and off and set up there while you play.
- With several of these mods installed, there is still only one menu.
- The menu starts in English and can be switched to Japanese. The language also applies to the settings screens of the mods. Its key (`MenuKey`), its language and the values you change are kept in `nativePC\plugins\CSharp\ModMenuSettings\ModMenuSettings.json`. Mods with a settings screen of their own keep their settings in their own json file.
- A value you changed in the menu is used again at the next start, even if you edit the mod's config file. To change it, use the menu again, or delete `ModMenuSettings.json` while the game is closed.

## Multiplayer

- It gives no gameplay advantage and sends nothing over the network itself. It only works on your own reward screen.
- With the default settings it also moves past the contribution page. If you want to see that page yourself, set `SkipContribution` to `false`.

## Known issues

- If items are still on the list after send-all or after selling, the mod does nothing more on that reward screen. Items still on the list when the reward screen closes may be lost, so deal with them by hand before you close the screen.
- By default, items that do not fit into the item box are sold without a prompt. If you do not want an item sold, set `SellOverflow` to `false`.
- Not shortened: the zenny and research point count animations, the intro animation of each screen, the opening of the reward screen (about 1.5 s) and the autosave wait.

## Works well with

- TravelQuick (shortens travel scenes): together with this mod, the hub quest departure, fast travel, the wingdrake landing and the walk after arriving are shorter too, not only the screens after a quest.

## Compatibility

- **DoubleConfirmSkip** (answers a Yes/No prompt for you after you answer it Yes once) and other mods that answer Yes/No questions automatically: once such a mod has learned the reward screen's sell Yes/No, the items on a page left to you because the box is full are sold without the question being shown. If DoubleConfirmSkip has learned that prompt, use version 1.0.1 or later (with `SellOverflow` on or off): an older version may answer a sell prompt you opened after this mod had already moved the page on, and the reward screen could skip the next page. With other such mods, do not let them learn the reward screen's sell question.

## Uninstallation

Close the game and delete the folder `nativePC\plugins\CSharp\QuestEndAuto`. When you have removed all mods by LoneWolfYamamoto, you can delete the folder `ModMenuSettings` too.

## Disclaimer

- This is an unofficial mod. It is not affiliated with Capcom or Nexus Mods. Monster Hunter is a trademark of Capcom Co., Ltd.
- The mod reads and writes values in the game's memory while the game runs. Back up your save data and use it at your own risk.
- The software is provided "as is", without warranty of any kind (see `LICENSE`). The author is not responsible for any damage resulting from its use.

## Credits

- SharpPluginLoader by Fexty (MIT License): https://github.com/Fexty12573/SharpPluginLoader

## Building from source

1. Install the .NET 8 SDK.
2. Copy `SharpPluginLoader.Core.dll` from `<game>\nativePC\plugins\CSharp\Loader\` into a folder named `ref` next to `QuestEndAuto.csproj` (or pass the folder with `-p:SplRefDir=<folder>/`).
3. Run `dotnet build -c Release`. The plugin is written to `bin\Release\net8.0\QuestEndAuto.dll`.

## License

MIT License, Copyright (c) 2026 LoneWolfYamamoto. See `LICENSE` (`LICENSE.txt` in the zip).

Source: https://github.com/LoneWolfYamamoto/QuestEndAuto

## 日本語

**クエスト終了後の画面を自動で進める**

クエスト終了後の報酬受け取り、ゼニー・調査ポイント、HR/MR ゲージなどの画面を、ボタンを押さずに進めます。報酬は全てボックスに入るときだけまとめて送り、入りきらない品は初期設定でゲームの売値で売却します。

### 概要

- クエスト終了後の報酬画面を、ボタンを押さずに進めます。ボタンを押したときと同じ動きをするので、報酬はいつもの順番で受け取れます。
- 通常報酬・オトモ報酬・鑑定結果のページは、全てボックスに入ると確かめられたときだけ、まとめてボックスへ送ります。入りきらない品は、下の `SellOverflow` で売却します。
- ゼニー・調査ポイント・HR/MR ゲージ・お知らせの画面は最後の待ちをすぐ終わらせ、ゲージは一度で伸ばしきります。結果一覧と貢献の画面も進めます。
- 自分で売却を選んだときは、確認に答えるまで待ちます。
- `SellOverflow`（初期値 `true`）：ボックスに入りきらない品をゲームの売値で売却し、所持数が上限の品があっても画面を進めます。入る品と入らない品が混ざったページでは、入る品を先にボックスへ送り（ゲームの送れなかった品のお知らせは出ません）、どこにも入らない品だけを売却します。`false` にすると、入りきらないおそれがあるページは手動に任せます。

### 使い方

導入するだけで動きます。キー操作は要りません。

オン/オフは設定ファイルの `Enabled`（初期値 `true`）で切り替えます。

- `F5` の設定メニュー：ゲームの途中で、オン/オフと、報酬をまとめてボックスへ送るか（`SendAllToBox`）、ボックスに入りきらない品を売るか（`SellOverflow`）、結果の画面を飛ばすか（`SkipMoneyScreens`、`FastForwardGauges`、`SkipContribution` を 1 つのチェックで）を切り替えられます。

### 主な設定

- `SendAllToBox`（初期値 `true`）：通常報酬・オトモ報酬・鑑定結果をまとめてボックスへ送ります。`false` にすると、これらのページは手動になります。
- `SellOverflow`（初期値 `true`）：ボックスに入りきらない品をゲームの売値で売却します（所持金はゲームの上限 99,999,999 で止まります。自分で売却したときと同じです）。`SendAllToBox` が `true` のときだけ動きます。ゲームが別に保管する品や売値のない品があるページ、MOD が動く前に確認やお知らせの窓が開いたページ（自分で開いた売却の確認にいいえと答えた場合も含みます）は、売却せずに手動に任せます。`false` にすると、入りきらないおそれがあるページは、いつも手動に任せます。
- `SkipMoneyScreens`（初期値 `true`）：ゼニー・調査ポイント・ゲージ・お知らせの画面の最後の待ちを終わらせ、結果一覧を進めます。
- `FastForwardGauges`（初期値 `true`）：HR/MR ゲージを一度で伸ばしきります。ランクアップの演出はそのまま出ます。
- `SkipContribution`（初期値 `true`）：貢献の画面を進めます。
- `StableFrames`（初期値 `12`）：ページが変わらないまま、このフレーム数待ってから動きます（1〜600）。
- `StableMs`（初期値 `200`）：`StableFrames` に加えて待つミリ秒です（0〜10000）。

全設定は上の英語の Settings の表にあります。

### マルチプレイ

- 有利になる機能はなく、MOD 自身は通信を送りません。自分の報酬画面でだけ動きます。
- 初期設定では貢献の画面も進めます。自分で見たいときは `SkipContribution` を `false` にしてください。

### 注意点

- まとめて送ったあと、または売却したあとに品が一覧に残ったときは、その報酬画面ではそれ以上何もしません。一覧に残った品は、報酬画面を閉じると失われるおそれがあります。残った品は自分で操作して処理してから、画面を閉じてください。
- 初期設定では、ボックスに入りきらない品は、確認を出さずに売却されます。売りたくない品があるときは、`SellOverflow` を `false` にしてください。
- ゼニー・調査ポイントのカウント、各画面が出てくる演出、報酬画面が開くときの演出（約 1.5 秒）、オートセーブの待ちは短くなりません。

### おすすめの組み合わせ

- TravelQuick（移動の場面を短くする MOD）：クエスト後の画面送りに加えて、拠点からクエストへの出発、ファストトラベル、翼竜から降りる場面、着いたあとの歩き出しも短くなります。

### 他の MOD との併用

- DoubleConfirmSkip（一度はいを選んだはい/いいえの確認に、次から自動で答える MOD）など、はい/いいえに自動で答える MOD：報酬画面の売却の確認を一度覚えると、それからは、ボックスが満杯で手動に任されたページの品が、確認なしで売られます。DoubleConfirmSkip にこの確認を覚えさせて使うときは、`SellOverflow` のオン・オフにかかわらず、1.0.1 以降を使ってください。古い版では、この MOD がページを進めたあとに、自分で開いた売却の確認へ答えてしまい、次のページが飛ばされることがあります。ほかの同じような MOD には、報酬画面の売却の確認を覚えさせないでください。

### クレジット

- SharpPluginLoader（Fexty、MIT License）：https://github.com/Fexty12573/SharpPluginLoader

### 必要なもの

- Monster Hunter: World: Iceborne（PC / Steam）ver. 15.23（build 421810）
- SharpPluginLoader 2.0.0（https://github.com/Fexty12573/SharpPluginLoader）と .NET 8 ランタイム。ほかの版では一部の機能が止まることがあります。

### 導入

- SharpPluginLoader 2.0.0 を先に導入します。
- zip をゲームフォルダ（`MonsterHunterWorld.exe` のある場所）に展開し、`nativePC\plugins\CSharp\QuestEndAuto\QuestEndAuto.dll` の位置に置かれるようにします。
- 設定ファイル `nativePC\plugins\CSharp\QuestEndAuto\QuestEndAuto.json` は初回起動時に作られます。編集はゲームを閉じてから行ってください。

### 設定メニュー（F5）

- ゲーム中に `F5` を押すと、設定メニューが開きます。この MOD に入っているので、ほかに導入するものはありません。
- メニューには、導入している SharpPluginLoader の MOD がすべて並びます。LoneWolfYamamoto の MOD は、ほとんどがゲーム中にオン/オフと設定を変えられます。
- この作者の MOD を複数入れていても、メニューは 1 つだけです。
- 初めは英語で、画面の上で日本語に切り替えられます。各 MOD の設定画面も同じ言語になります。メニューのキー（`MenuKey`）、言語、変えた値は `nativePC\plugins\CSharp\ModMenuSettings\ModMenuSettings.json` に残ります。自分の設定画面を持つ MOD の設定は、その MOD の json に残ります。
- メニューで変えた値は、MOD の設定ファイルを書き換えても、次の起動でまた使われます。変えるときはメニューで変え直すか、ゲームを閉じて `ModMenuSettings.json` を削除してください。

### 削除

- ゲームを閉じて `nativePC\plugins\CSharp\QuestEndAuto` フォルダを削除します。
- この作者の MOD をすべて削除したら、`ModMenuSettings` フォルダも削除できます。

### 注意

- 非公式の MOD です。Capcom および Nexus Mods とは関係ありません。Monster Hunter は株式会社カプコンの商標です。
- ゲームの実行中にメモリ上の値を読み書きします。セーブデータのバックアップを取り、自己責任でお使いください。
- 無保証です。使用によって生じた損害について、作者は責任を負いません。

### ライセンス

- MIT License（Copyright (c) 2026 LoneWolfYamamoto）。ソース：https://github.com/LoneWolfYamamoto/QuestEndAuto
