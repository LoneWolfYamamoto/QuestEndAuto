# Quest End Auto (QuestEndAuto) 1.0.0

Goes through the screens after a quest without button presses: the reward pages, zenny and research points, the HR / MR gauges and more. Rewards are sent to the item box all at once only when everything surely fits, and nothing is ever sold.

## What it does

- Goes through the reward screen after a quest without you pressing a button. On each page it does what your own button press would do, so you get every reward in the usual order.
- Item rewards, Palico rewards and appraisal results: "Send all to the item box" is used only when the mod has checked that everything left on the page fits into the item box. If anything might not fit, the page is left to you.
- Zenny, research point, HR / MR gauge and notice screens: the final wait of each screen ends at once, and the gauges fill to their final value in one step. The result list and the contribution page are moved on as well.
- It never sells. If you choose to sell something yourself, it waits until you have answered the question.

## Requirements

- Monster Hunter: World: Iceborne (PC / Steam), game version 15.23 (build 421810).
- SharpPluginLoader 2.0.0 (https://github.com/Fexty12573/SharpPluginLoader) and the .NET 8 runtime. With another version of SharpPluginLoader some features may switch themselves off.

## Installation

1. Install SharpPluginLoader 2.0.0 first.
2. Extract the zip into the game folder (the folder that contains `MonsterHunterWorld.exe`), so that `nativePC\plugins\CSharp\QuestEndAuto\QuestEndAuto.dll` exists.
3. The config file `nativePC\plugins\CSharp\QuestEndAuto\QuestEndAuto.json` is created on the first start. Edit it while the game is closed.

## Usage

Install it and it works. There are no keys.

Turn the mod on or off with `Enabled` in `QuestEndAuto.json` (default `true`).

## Settings

| Setting | Default | Description |
|---|---|---|
| `Name` | `"QuestEndAuto"` | Plugin name used by SharpPluginLoader. Do not change. |
| `Version` | `"1"` | SharpPluginLoader's config-format field, not the mod version. Do not change. |
| `Enabled` | `true` | `false`: the mod does nothing. |
| `SendAllToBox` | `true` | Send item rewards, Palico rewards and appraisal results to the item box when everything fits. `false`: these pages are left to you. |
| `SkipMoneyScreens` | `true` | End the final wait of the zenny, research point, gauge and notice screens, and move on from the result list. |
| `SkipContribution` | `true` | Move on from the contribution page. |
| `FastForwardGauges` | `true` | Fill the HR / MR gauges to their final value at once. Rank-up animations still play. |
| `StableFrames` | `12` | Frames a page must stay unchanged before the mod acts. Allowed: 1-600; a value outside is set to the nearest limit. |
| `StableMs` | `200` | Milliseconds to wait on top of `StableFrames`. Allowed: 0-10000; a value outside is set to the nearest limit. |
| `WriteLog` | `false` | `true`: write a detailed log to `nativePC\plugins\CSharp\QuestEndAuto\logs\`. A new file is made at every start; old files are not deleted. |

## Multiplayer

- It gives no gameplay advantage and sends nothing over the network itself. It only works on your own reward screen.
- With the default settings it also moves past the contribution page. If you want to see that page yourself, set `SkipContribution` to `false`.

## Known issues

- If items are still on the list after send-all, the mod does nothing more on that reward screen. Items still on the list when the reward screen closes may be lost, so deal with them by hand before you close the screen.
- Not shortened: the zenny and research point count animations, the intro animation of each screen, the opening of the reward screen (about 1.5 s) and the autosave wait.

## Works well with

- TravelQuick (shortens travel scenes): together with this mod, the hub quest departure, fast travel, the wingdrake landing and the walk after arriving are shorter too, not only the screens after a quest.

## Compatibility

- **DoubleConfirmSkip** (answers a Yes/No prompt for you after you answer it Yes once) and other mods that answer Yes/No questions automatically: if such a mod has learned the sell Yes/No, the items on a page left to you because the box is full could be sold without the question being shown. DoubleConfirmSkip always shows the sell prompts with its default settings, so keep them in its `AskKeys`. With other such mods, do not let them learn the sell question.

## Uninstallation

Close the game and delete the folder `nativePC\plugins\CSharp\QuestEndAuto`.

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

クエスト終了後の報酬受け取り、ゼニー・調査ポイント、HR/MR ゲージなどの画面を、ボタンを押さずに進めます。報酬は全てボックスに入ると確かめられたときだけまとめて送り、売却はしません。

### 概要

- クエスト終了後の報酬画面を、ボタンを押さずに進めます。ボタンを押したときと同じ動きをするので、報酬はいつもの順番で受け取れます。
- 通常報酬・オトモ報酬・鑑定結果のページは、全てボックスに入ると確かめられたときだけ、まとめてボックスへ送ります。入りきらないおそれがあるページは手動に任せます。
- ゼニー・調査ポイント・HR/MR ゲージ・お知らせの画面は最後の待ちをすぐ終わらせ、ゲージは一度で伸ばしきります。結果一覧と貢献の画面も進めます。
- 売却はしません。自分で売却を選んだときは、確認に答えるまで待ちます。

### 使い方

導入するだけで動きます。キー操作はありません。

オン/オフは設定ファイルの `Enabled`（初期値 `true`）で切り替えます。

### 主な設定

- `SendAllToBox`（初期値 `true`）：通常報酬・オトモ報酬・鑑定結果をまとめてボックスへ送ります。`false` にすると、これらのページは手動になります。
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

- まとめて送ったあとに品が一覧に残ったときは、その報酬画面ではそれ以上何もしません。一覧に残った品は、報酬画面を閉じると失われるおそれがあります。残った品は自分で操作して処理してから、画面を閉じてください。
- ゼニー・調査ポイントのカウント、各画面が出てくる演出、報酬画面が開くときの演出（約 1.5 秒）、オートセーブの待ちは短くなりません。

### おすすめの組み合わせ

- TravelQuick（移動の場面を短くする MOD）：クエスト後の画面送りに加えて、拠点からクエストへの出発、ファストトラベル、翼竜から降りる場面、着いたあとの歩き出しも短くなります。

### 他の MOD との併用

- DoubleConfirmSkip（一度はいを選んだはい/いいえの確認に、次から自動で答える MOD）など、はい/いいえに自動で答える MOD：売却の確認を覚えていると、ボックスが満杯で手動に任されたページの品が、確認なしで売られるおそれがあります。DoubleConfirmSkip は初期設定では売却の確認をいつも出すので、`AskKeys` に残したまま使ってください。ほかの MOD を併用するときは、売却の確認を覚えさせないでください。

### クレジット

- SharpPluginLoader（Fexty、MIT License）：https://github.com/Fexty12573/SharpPluginLoader

### 必要なもの

- Monster Hunter: World: Iceborne（PC / Steam）ver. 15.23（build 421810）
- SharpPluginLoader 2.0.0（https://github.com/Fexty12573/SharpPluginLoader）と .NET 8 ランタイム。ほかの版では一部の機能が止まることがあります。

### 導入

- SharpPluginLoader 2.0.0 を先に導入します。
- zip をゲームフォルダ（`MonsterHunterWorld.exe` のある場所）に展開し、`nativePC\plugins\CSharp\QuestEndAuto\QuestEndAuto.dll` の位置に置かれるようにします。
- 設定ファイル `nativePC\plugins\CSharp\QuestEndAuto\QuestEndAuto.json` は初回起動時に作られます。編集はゲームを閉じてから行ってください。

### 削除

- ゲームを閉じて `nativePC\plugins\CSharp\QuestEndAuto` フォルダを削除します。

### 注意

- 非公式の MOD です。Capcom および Nexus Mods とは関係ありません。Monster Hunter は株式会社カプコンの商標です。
- ゲームの実行中にメモリ上の値を読み書きします。セーブデータのバックアップを取り、自己責任でお使いください。
- 無保証です。使用によって生じた損害について、作者は責任を負いません。

### ライセンス

- MIT License（Copyright (c) 2026 LoneWolfYamamoto）。ソース：https://github.com/LoneWolfYamamoto/QuestEndAuto
