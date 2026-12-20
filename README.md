# Nonand2 Portraits（立ち絵・戦闘キャラ差し替え）

**[ダウンロード](../../releases)** ｜ [入れ方](#入れ方) ｜ [会話の立ち絵](#会話の立ち絵を差し替える) ｜ [戦闘キャラ](#戦闘キャラを差し替える) ｜ [ゲームの Steam ページ](https://store.steampowered.com/app/3942480/)

**English:** Unofficial character replacement mod (prototype, BepInEx plugin) for the single-player Steam game *The NOexistenceN of Morphean Paradox : The Forest of Silver Shallots* (不/存在的逐梦者：银葱之森, app ID 3942480). It shows your own PNG files as the character portraits in conversations, and your own Spine 4.1 skeletons in place of the battle characters. No artwork is included except one original sample skeleton. Documentation is in Japanese.

『存在/しない逐夢者：銀葱の森』用の BepInEx プラグインです。キャラの見た目を、自分で用意したデータに差し替えます。

| 差し替える場所 | 用意するもの | 割り当てファイル |
| --- | --- | --- |
| **会話の立ち絵**（表情差分にも対応） | PNG 画像 | `nonand2.portraits.txt` |
| **戦闘中のキャラ**（ミニキャラ）※ 0.2.0 で追加 | Spine 4.1 のデータ | `nonand2.portraits.battle.txt` |

- 2 つの機能は別々に動きます。片方だけ使うこともできます。割り当てを書いていないキャラは、ゲームの見た目のままです。
- ゲームのファイルは書き換えません。メモリ上で差し替えるだけなので、割り当てを消すか MOD を外せば元に戻ります。
- **立ち絵の画像は入っていません。** 戦闘キャラ用には、この MOD 用に作ったオリジナルのサンプル 1 体（`sample_maru`）だけが入っています。
- 0.2.0 は試作版です。確認できている範囲は下の「[動作確認の状況](#動作確認の状況020)」を見てください。

非公式の MOD です。ゲームの開発元・販売元とは関係ありません。

## ダウンロード

ビルド済みファイルは [Releases](../../releases) の `Nonand2Portraits-*.zip` です（DLL、説明書、戦闘キャラのサンプル入り）。

## 入れ方

**必要なもの**

| 必要なもの | ダウンロード |
| --- | --- |
| ゲーム本体（Steam 版） | [Steam ストアページ](https://store.steampowered.com/app/3942480/) |
| BepInEx 6（IL2CPP / Windows x64 版） | [BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.793+dbc82f0.zip](https://builds.bepinex.dev/projects/bepinex_be/793/BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.793%2Bdbc82f0.zip)（直接ダウンロード、約 34 MB） |
| この MOD | [Releases](https://github.com/ymd3bro/nonand2-portraits/releases) の `Nonand2Portraits-*.zip` |

BepInEx のほかのビルドは[公式の一覧](https://builds.bepinex.dev/projects/bepinex_be)にあります（`BepInEx-Unity.IL2CPP-win-x64-` で始まる zip を選びます）。
開発時の環境は BepInEx 6.0.0-be.793、Unity 2022.3.62f2、Steam ビルド 25821321 です。

1. BepInEx 6 (IL2CPP) をゲームフォルダに入れ、一度ゲームを起動して終了する。
2. `Nonand2Portraits.dll` を `<ゲームフォルダ>\BepInEx\plugins\` に置く。
3. ゲームを一度起動して終了すると、`<ゲームフォルダ>\BepInEx\config\` に設定ファイル `nonand2.portraits.cfg` と、
   割り当てファイル 2 つ（`nonand2.portraits.txt`、`nonand2.portraits.battle.txt`）ができる。
4. 使いたい機能のデータを用意して、割り当てファイルに書く（下のそれぞれの節）。

外すときは、この DLL を削除します。

### 起動時に出る黒い画面（BepInEx のコンソール）を消す

BepInEx を入れると、ゲームの起動時に、ログを表示する黒い画面（コンソール）が一緒に開きます。出したくないときは、
`<ゲームフォルダ>\BepInEx\config\BepInEx.cfg` をメモ帳で開き、`[Logging.Console]` の `Enabled` を `false` にします。

```ini
[Logging.Console]
Enabled = false
```

- コンソールを消しても、ログは `<ゲームフォルダ>\BepInEx\LogOutput.log` に残ります。
- `BepInEx.cfg` は、BepInEx を入れてゲームを一度起動すると作られます。BepInEx を入れ直すと、この設定は元（表示する）に戻ります。
- コンソールに赤い字で出る `A scripted object ... has a different serialization layout when loading` は、ゲーム自身が毎回出しているもので、MOD とは関係ありません。

### 前の版から上げるとき

- **Nonand2 Portraits 0.1.0 から**：DLL を置き換えるだけです。立ち絵の設定と割り当てはそのまま使えます。
- **単体版の Nonand2 Battle Skins 0.1.0 から**：機能はこの MOD に入りました。次のように移してください。
  - `Nonand2BattleSkins.dll` を削除する（両方入れたままだと、同じキャラに 2 重に表示されます）。
  - スキンのフォルダを `BepInEx\plugins\Nonand2BattleSkins\` から `BepInEx\plugins\Nonand2Portraits\battle\` へ移す。
  - 割り当てファイル `nonand2.battleskins.txt` の名前を `nonand2.portraits.battle.txt` に変える（書き方は同じです）。
  - 設定は `nonand2.portraits.cfg` の `[Battle]` に移りました。変えていた項目があれば書き直してください。

## 会話の立ち絵を差し替える

### 画像の置き方

画像フォルダは、既定では `<ゲームフォルダ>\BepInEx\plugins\Nonand2Portraits\` です。
別の場所にある画像をそのまま使いたいときは、設定ファイル `nonand2.portraits.cfg` の `ImageFolder` にそのフォルダを書きます（コピーは不要です）。

1 人分の画像のまとまりを「画像セット」と呼びます。セット名は自由です（日本語でも可）。

```
<画像フォルダ>\
  アリス.png                    … 表情差分が無い場合は、この 1 枚だけで OK
  expressions\
    アリス\
      アリス_00.png             … 表情差分。1 枚ごとに全身が描かれた絵（顔だけの絵ではありません）
      アリス_01.png
      アリス_02.png
```

- 表情差分は `expressions\<セット名>\*.png` か `<セット名>\*.png` に置きます。名前順に並べたときの 1 枚目が「基本の表情」です。
- 画像の「ラベル」は、ファイル名から `<セット名>_` と `.png` を取ったものです（上の例では `00`、`01`、`02`）。
- 背景が透明な PNG を使ってください。大きさは自由で、表示するときに元の立ち絵と同じ高さに合わせます。
- 画像は必要になったときに読み込みます。大きい画像は、初めて表示する瞬間に少し止まることがあります。

### 立ち絵の割り当てファイル

`<ゲームフォルダ>\BepInEx\config\nonand2.portraits.txt`（最初の起動で、説明つきの空のファイルができます）。

```
[Lilith]
set = アリス

[Sartre]
set = my_character

[Karen/2]
set = karen_dress
```

- `[キャラ名]` … そのキャラの立ち絵すべてを差し替えます。
- `[キャラ名/体の名前]` … その体（衣装・ポーズ）だけ別の画像セットにします。
- 書いていないキャラは、ゲームの絵のままです。
- 名前に `CG` が入る体（`VICG` など。1 枚絵です）は、`[キャラ名/VICG]` のように名指ししない限り差し替えません。
- 書き換えたら、ゲーム中に **F6** で読み直せます（再起動は不要）。

### キャラ名と体の名前

ゲーム内部の名前を使います。会話スクリプトに出てくる名前と体は次のとおりです（Steam ビルド 25821321 時点）。

Lilith (1/2/VICG)、Sartre (1/2/VICG)、Green (1/2/VICG)、Fouco (1/2/VICG)、Karen (1/2/VICG)、Elin (1)、Main (1/VICG)、
Lilith_Just (4/5)、Lilith_Black (1)、Blackkaren (1)、wilson (1)、Abwilson (1)、Ronnie (1/2)、Hagati (1/2/3)、Toru (1/2)、
Ande、Omar、Lomake、Jerry、Tom、cheater、Trader、Doria、Baymon、Baker、Corean、Rahabe、Bottle、Blackman、Misori、Yakuza、
Npc1、NPC2、Npc4、Npc5、Npc6、Npc7、Npc8 (2)、Npc9、Npc14～Npc20、Npc26～Npc29、Npc31 (1/2)

- かっこが無いキャラの体は `1` だけです。
- どの名前がどのキャラかは、そのキャラが画面に出たときに `BepInEx\LogOutput.log` へ 1 回出る
  `Character 'Lilith' ...: body '1' ...` の行で分かります。調整モード（F7）でも、画面にいるキャラの名前が出ます。

### 調整モードとプレビュー

- **F7** … 調整モード ON/OFF。対象は、いちばん最近表示された差し替え中のキャラです。
- **F8** … プレビュー。割り当て済みのキャラを、会話を始めずにその場に表示します。押すたびに次のキャラ、最後の次で消えます。

**調整モード（F7）中のキー**

| キー | 内容 |
| --- | --- |
| `,` / `.` | いまの表情に使う画像を、前 / 次の 1 枚に変える |
| `Backspace` | いまの表情の画像を「自動」に戻す |
| `←` `→` `↑` `↓` | 位置を動かす（`Shift` を押しながらで速く） |
| `PageUp` / `PageDown` | 大きくする / 小さくする（上の端を基準に伸び縮みします） |
| `Tab` | 対象を、画面にいる別のキャラに変える |

変えた内容は、割り当てファイルに自動で書き込まれます（`scale` `x` `y` `face.<表情名> = <ラベル>`）。

### 表情の対応について

ゲームの表情は「表情名」（多くは `0`～`50` くらいの番号、キャラによっては `smile1` などの単語）で指定されています。
この MOD は、それを画像セットの 1 枚に対応させます。

- **自動の対応は、意味を見ていません。** 番号 n → 名前順で n 番目の画像（枚数を超えたら最初に戻る）、
  `normal…` と `noface` → 1 枚目、ほかの単語 → その単語ごとに決まった 1 枚、という機械的な割り振りです。
  ゲームで笑っている場面に、笑顔の画像が出るとは限りません。
- 合わせたいときは、その表情が出ている場面で調整モード（F7）にして `,` `.` で選びます。選んだ結果は保存され、
  同じキャラの同じ表情名に、次からその画像が使われます。
- プレビュー（F8）は、体 `1`・表情 `0` の状態を表示します。位置と大きさを合わせるのに使えます。

## 戦闘キャラを差し替える

戦闘中のキャラ（ミニキャラ）の代わりに、自分で用意した Spine 4.1 のデータを表示します。
戦闘の進み方（ダメージが出るタイミング、行動の終わり）は変わりません。ゲーム自身のキャラは見えなくなるだけで、裏で動き続けています。

### スキンの用意

1 体ぶんのデータを 1 つのフォルダに入れます。フォルダ名がスキンの名前になります。
置き場所は、既定では `<ゲームフォルダ>\BepInEx\plugins\Nonand2Portraits\battle\` です。

```
<ゲームフォルダ>\BepInEx\plugins\Nonand2Portraits\battle\
  sample_maru\
    sample_maru.json      … スケルトン（.json か .skel のどちらか 1 つ）
    sample_maru.atlas     … アトラス
    sample_maru.png       … アトラスに書かれた名前の画像（複数ページも可）
```

サンプルを試すなら、zip の `sample\battle\sample_maru` フォルダを、上の `battle` フォルダへそのままコピーします。

- **Spine 4.1 で書き出したデータが必要です。** このゲームの Spine ランタイムは 4.1 で、3.8 や 4.2 など別のバージョンのデータは読めません
  （読み込み時にバージョンを見て、違う場合はログに出します）。
- アトラスのページ名は、小文字の `.png` で終わる必要があります。
- 画像は、ふつうの（乗算済みでない）PNG で構いません。読み込み時に自動で処理します。アトラスに `pma:true` と書かれていればそのまま使います。
  ふちが黒っぽい・白っぽいときは、設定の `Premultiply` を `No` か `Yes` に変えてください。
- キャラは **右向き** で、**足もとが原点（0, 0）** になるように作ってください。左向きのデータは、割り当てファイルで `flip = true` にします。
- 大きさは自由です。待機ポーズの高さが、元のキャラの高さと同じになるように自動で合わせます。

### アニメーションの名前

ゲームは次の名前のアニメーションを再生します。同じ名前のアニメーションをスキンに入れておくと、そのまま使われます。

| ゲームのアニメ名 | 場面 | 同じ名前が無いときに探す名前 |
| --- | --- | --- |
| `Idle` | 待機（ループ） | idle / stand / default / wait |
| `Ready` | 行動の構え | ready / prepare |
| `Skill` ＋番号（`Skill1101` など） | 技 | skill / attack / atk / cast |
| `Damaged` | 被ダメージ | damaged / damage / hurt / hit |
| `Die` | 戦闘不能 | die / dead / death |
| `Guard` | 防御 | guard / defend / defense / block |

- どれにも当てはまらないときは、待機のアニメーションを代わりに表示し、ログにその旨を 1 回出します。
- 技ごとに別のアニメーションを使いたいときは、スキンに `Skill1101` のような名前で入れるか、割り当てファイルで `anim.Skill1101 = 自分のアニメ名` と書きます。
  そのキャラが持っているアニメ名は、戦闘に出たときに `BepInEx\LogOutput.log` の `Battle: Actor 1001 ...` の行に一覧で出ます。
- ループしないアニメーションは、ゲーム自身のアニメーションと同じ長さになるように再生速度を合わせます（設定 `MatchLength`）。

### 戦闘キャラの割り当てファイル

`<ゲームフォルダ>\BepInEx\config\nonand2.portraits.battle.txt`（最初の起動で、説明つきの空のファイルができます）。

```
[1001]
skin = sample_maru

[2001]
skin = sample_maru
scale = 1.2
y = 0.05
flip = true
anim.Skill* = Skill

[enemy]
skin = my_monster
```

| 書き方 | 内容 |
| --- | --- |
| `[キャラID]` | その ID のキャラを差し替える |
| `[ally]` / `[enemy]` | ID で指定していない味方 / 敵すべて |
| `skin = フォルダ名` | 使うスキン |
| `scale = 1` | 大きさ（1 = 元のキャラと同じ高さ） |
| `x = 0` / `y = 0` | 位置のずれ。元のキャラの高さを 1 とした割合（`y = 0.1` で 1 割ぶん上へ） |
| `flip = false` | `true` で左右を反転 |
| `anim.<ゲームのアニメ名> = <自分のアニメ名>` | アニメーションの対応。`anim.Skill* = attack` のように `*` で「～で始まる」を表せます |

書き換えたら、ゲーム中に **F9** で読み直せます（スキンのファイルも読み直します）。

### キャラ ID

Steam ビルド 25821321 時点の一覧です。

| ID | 名前 | ID | 名前 |
| --- | --- | --- | --- |
| 1000 | あなた | 2014 | ゴブリン長槍兵 |
| 1001 | リリス | 2015 | ゴブリン料理長 |
| 1002 | カレン・スカーレット | 2016 | ゴブリン豚騎士 |
| 1003 | シャトールー | 2017 | イノシシ |
| 1004 | フーコ | 2021 | 狩猟蔦 |
| 1005 | グリーン・ローランド | 2022 | 影化狩猟蔦 |
| 1006 | 無我のあなた | 2071 | 魚人武士 |
| 1007 | 影化したあなた | 2072 | 海老兜武士 |
| 2001 | ボリン | 2076～2079 | 魚人武士（衣装ちがい） |
| 2002 | ぷにぷにボリン | 2082 | ハガティ |
| 2003 | 妖影ボリン | 2083 | 業魔の戦士1 |
| 2004 | 硬化ボリン | 2091 | 影化ウィルソン |
| 2005 | 三連ボリン | 2111 | 変形獣 |
| 2011 | 毒牙ゴブリン | 2121 | グリフィン兵 |
| 2012 | 盾持ちゴブリン | 2122 | 野盗 |
| 2013 | ボーンクラッシャー | 2123 | 影化兵士 |

一覧に無いキャラも、戦闘に出たときにログへ `Battle: Actor <ID> (Ally / Enemy ...)` と出ます。

### 戦闘に入らずに確かめる

設定の `[Battle]` `TestActors` にキャラ ID をカンマ区切りで書く（例：`1001,2001`）と、タイトル画面が出て数秒後に、
そのキャラを画面の外に作って 待機 → 技 → 被ダメージ → 戦闘不能 の順に再生し、様子を画像に保存します。
その ID に `[キャラID]` でスキンを割り当てておいてください（`[ally]` `[enemy]` はこのテストでは使われません）。

- 保存先：`<ゲームフォルダ>\BepInEx\portraits-battle-test-1-idle.png` など 4 枚。
- 各キャラについて、左に差し替え後、右にゲーム本来の姿が並びます。大きさや向きを見比べられます。
- 終わったら `TestActors` を空に戻してください。

起動のたびに、割り当てたスキンが読めるかどうかの確認も行い、結果をログに出します（`Battle: Check: skin '...' is fine` / `cannot be loaded`）。

### サンプル `sample_maru`

この MOD 用に作ったオリジナルのマスコット「まる」です。データの作り方の見本として使えます。

- `sample\battle\sample_maru\sample_maru.json` … 手書きの Spine 4.1 形式のスケルトン（ボーン 8 本、アニメーション 6 つ）
- `sample\battle\sample_maru\sample_maru.atlas` … アトラス
- `sample\battle\sample_maru\sample_maru.png` … 絵。`tools\make_sample.ps1` で描いています

## キー

| キー | 内容 |
| --- | --- |
| `F6` | 立ち絵の割り当てファイルを読み直す |
| `F7` | 立ち絵の調整モード ON/OFF |
| `F8` | 立ち絵のプレビュー |
| `F9` | 戦闘キャラの割り当てファイルとスキンを読み直す |

4 つとも設定ファイルで変えられます。

## 設定ファイル

`<ゲームフォルダ>\BepInEx\config\nonand2.portraits.cfg`

| セクション | 項目 | 既定値 | 内容 |
| --- | --- | --- | --- |
| General | `Enabled` | `true` | `false` で立ち絵の差し替えをやめる |
| General | `ImageFolder` | （空） | 立ち絵の画像フォルダ。空なら `BepInEx\plugins\Nonand2Portraits` |
| General | `MappingFile` | （空） | 立ち絵の割り当てファイル。空なら `BepInEx\config\nonand2.portraits.txt` |
| General | `KeepBodies` | `CG` | この言葉（カンマ区切り）が名前に入る体は、名指ししない限り差し替えない |
| General | `CacheMB` | `768` | 読み込んだ画像に使うメモリの上限（MB）。超えると、使っていない古い画像から手放します |
| General | `ShowMessages` | `true` | キーを使ったときに画面へ短い案内を出す（立ち絵・戦闘キャラ共通） |
| Battle | `Enabled` | `true` | `false` で戦闘キャラの差し替えをやめる |
| Battle | `SkinFolder` | （空） | スキンを置くフォルダ。空なら `BepInEx\plugins\Nonand2Portraits\battle` |
| Battle | `MappingFile` | （空） | 戦闘キャラの割り当てファイル。空なら `BepInEx\config\nonand2.portraits.battle.txt` |
| Battle | `MatchLength` | `true` | ループしないアニメーションの長さを、ゲーム自身のアニメーションに合わせる |
| Battle | `MirrorColor` | `true` | ゲームが元のキャラに付ける色・透明度（暗くする、消える）を写す |
| Battle | `Mix` | `0.1` | アニメーションの切り替わりをなめらかにする時間（秒）。0 で即座に切り替え |
| Battle | `Premultiply` | `Auto` | 画像の色に透明度を掛けて読むか（`Auto` / `Yes` / `No`） |
| Battle | `TestActors` | （空） | 「[戦闘に入らずに確かめる](#戦闘に入らずに確かめる)」を参照 |
| Keys | `Reload` | `F6` | 立ち絵の読み直しのキー |
| Keys | `Tuning` | `F7` | 立ち絵の調整モードのキー |
| Keys | `Preview` | `F8` | 立ち絵のプレビューのキー |
| Keys | `BattleReload` | `F9` | 戦闘キャラの読み直しのキー |

キーには Unity の KeyCode 名を書きます（`F6`、`Tab`、`Keypad0` など）。`None` でそのキーを無効にします。

## 動作確認の状況（0.2.0）

**立ち絵**

- **確認したこと**（0.1.0 のとき、タイトル画面でのプレビューで）：差し替えた画像が表示されること、元の立ち絵に合わせた大きさと位置になること、
  調整モードの表情切り替え（`,` `.`）と大きさ・位置の変更、変更が割り当てファイルに保存されること、8 キャラ分のプレビューでエラーが出ないこと。
  0.2.0 では立ち絵の処理は変えていません。0.2.0 で確かめたのは、0.1.0 の設定と割り当てがそのまま読み込まれ、エラーなく起動するところまでです。
- **まだ確認していないこと**：実際の会話の中での見え方（フェードイン・フェードアウト、複数キャラの並び、会話中の表情の切り替わり、
  話していないキャラを暗くする演出）、長く遊んだときのメモリの増え方、探索画面の隊長の立ち絵。

**戦闘キャラ**

- **確認したこと**（0.2.0 で、上のテスト機能と同梱のサンプルを使って）：.json のスキンの読み込み、ゲームのマテリアルでの表示、
  待機ポーズの高さ合わせ、元のキャラを隠すこと、待機・技・被ダメージ・戦闘不能でのアニメーションの連動、
  戦闘キャラの更新処理へのフックが毎フレーム呼ばれること。.skel（バイナリ）は、ゲーム自身の Spine 4.1.24 のファイルを
  同じ読み込み処理に通して読めることまで確認しました。
- **まだ確認していないこと**：**実際の戦闘の中での表示**（ID での割り当て、`[ally]` `[enemy]`、キャラ同士の重なり順、
  選択中や対象選択のときの色、戦闘不能で消えるときの見え方、技の演出とのタイミング）、.skel 形式のスキンを置いたときの表示、
  F9 の読み直し、複数ページのアトラス、`flip` での左右反転の向き。

うまく動かないときは `BepInEx\LogOutput.log` の「Nonand2 Portraits」の行を見てください（戦闘キャラの行は `Battle:` で始まります）。
`... failed (n/3)` が 3 回続くと、その機能だけ止まります。ゲーム本体には影響しません。

## 注意

- 差し替えるのは **会話の立ち絵** と **戦闘中のキャラ** です。編成画面のミニキャラ、メニューの顔アイコン、1 枚絵の CG は変わりません。
- 戦闘キャラを差し替えると、技のエフェクト（斬撃などの演出）は表示されません。ゲーム本来のキャラのデータに含まれているためです。
  被弾時に白く光る演出や輪郭線も、差し替えたスキンには付きません。
- 使う画像やデータは、自分で作ったものや、使ってよいと確認できたものにしてください。
  この MOD とリポジトリには、ゲームのデータも、ほかの作品のデータも含まれていません。
- ゲームのアップデートで動かなくなることがあります。キャラ名やキャラ ID の一覧も、更新で変わる可能性があります。
- シングルプレイ用です。使用は自己責任でお願いします。
- 不具合があれば `BepInEx\LogOutput.log` の該当行を添えて [Issues](../../issues) で教えてください。

## しくみ

**立ち絵**（`Nonand2Portraits.cs`）

- ゲームは、会話スクリプトの `char_creat <名前> <体> <表情>` で立ち絵のプレハブを生成し、`YarnCharacter` という部品を付けます。
  プレハブの直下にある画像が「体」、その下にある画像が、体の上に重ねる「表情」です。
- この MOD は `YarnCharacter.Awake` と `YarnCharacter.ChangeFace` の後に動きます。表示中の「体」の画像を用意した PNG に入れ替え、
  PNG には顔が描かれているので、ゲームの「表情」の画像は非表示にします。
- 大きさは、元の立ち絵のうち実際に絵が描かれている範囲（スプライトの輪郭から求めます）と同じ高さにし、上の端と左右の中心を合わせます。

**戦闘キャラ**（`BattleSkins.cs`）

- ゲームは戦闘が始まると、キャラのプレハブを生成して `ActorController` という部品を付け、その中の `CharacterSpine`（Spine のアニメーション）を
  `Idle`、`Skill1101` などの名前で再生します。ダメージのタイミングや行動の終わりは、このアニメーションが出すイベントで決まります。
- この MOD は `ActorController.Update` の後で動きます。`CharacterSpine` の子に自分のスキンを表示するオブジェクトを作り、
  元のキャラは「描かない」設定にします（動きは止めません）。
- 毎フレーム、元のキャラが再生しているアニメーション・色・描画順を見て、スキン側に写します。
- スキンは、アトラスと画像からマテリアルを作り（シェーダーと設定はゲームのキャラのものを写します）、ゲームに入っている Spine 4.1 の読み込み処理で読みます。

キーは、どちらも `SceneController.Update` の後で読んでいます。

## ビルド

```powershell
.\build.ps1 -GameDir 'D:\SteamLibrary\steamapps\common\nonand2'
```

- [.NET SDK（8 以降）](https://dotnet.microsoft.com/ja-jp/download)の C# コンパイラを使います。インターネットからの取得はありません。
  SDK が PATH に無い場合は `-Dotnet 'C:\...\dotnet.exe'` で場所を指定します。
- ゲームフォルダに BepInEx 6 を入れ、一度ゲームを起動してある必要があります（`BepInEx\interop` を参照します）。

## 更新履歴

- **0.2.0** … 戦闘キャラの差し替えを追加（単体で出していた Nonand2 Battle Skins 0.1.0 を統合）。Spine 4.1 のスキン、アニメーションの対応づけ、
  読み直しキー（F9）、戦闘に入らないテスト機能、サンプル 1 体。立ち絵の機能は 0.1.0 のままです。
- **0.1.0** … 最初の版（試作版）。立ち絵の差し替え、表情差分、調整モード、プレビュー。

## 関連

同じゲーム用の MOD です。それぞれ独立していて、片方だけでも使えます。

- [nonand2-dialog-keys](https://github.com/ymd3bro/nonand2-dialog-keys) … 会話の選択肢を数字キーで選ぶ、キー設定、敵レベルや依頼の推奨Lv の表示などのプラグイン
- [nonand2-trainer](https://github.com/ymd3bro/nonand2-trainer) … シングルプレイ用のトレーナー
- [nonand2-jp-patch](https://github.com/ymd3bro/nonand2-jp-patch) … 非公式の日本語化パッチ
- [nonand2-inflation](https://github.com/ymd3bro/nonand2-inflation) … HP やダメージをレベルに応じてインフレさせる MOD（試作版）

## ライセンス

[MIT License](LICENSE)（サンプル `sample_maru` を含みます）
