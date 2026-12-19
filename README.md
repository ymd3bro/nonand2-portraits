# Nonand2 Portraits（立ち絵差し替え）

**[ダウンロード](../../releases)** ｜ [入れ方](#入れ方) ｜ [画像の置き方](#画像の置き方) ｜ [ゲームの Steam ページ](https://store.steampowered.com/app/3942480/)

**English:** Unofficial portrait replacement mod (prototype, BepInEx plugin: shows your own PNG files as the character portraits in conversations, no pictures included) for the single-player Steam game *The NOexistenceN of Morphean Paradox : The Forest of Silver Shallots* (不/存在的逐梦者：银葱之森, app ID 3942480). Documentation is in Japanese.

『存在/しない逐夢者：銀葱の森』用の BepInEx プラグインです。
**会話に出てくるキャラの立ち絵を、自分で用意した PNG 画像に差し替えます。** 表情差分（表情ごとの画像）にも対応しています。

- ゲームのファイルは書き換えません。画像はメモリ上で差し替えるだけなので、設定を消すか MOD を外せば元の絵に戻ります。
- **画像は入っていません。** 差し替えに使う画像は自分で用意してください。
- 0.1.0 は試作版です。確認できている範囲は下の「動作確認の状況」を見てください。

非公式の MOD です。ゲームの開発元・販売元とは関係ありません。

## ダウンロード

ビルド済みファイルは [Releases](../../releases) の `Nonand2Portraits-*.zip` です。

## 入れ方

必要なもの：ゲーム本体（Steam 版）と、[BepInEx 6（IL2CPP / Windows x64 版）](https://builds.bepinex.dev/projects/bepinex_be)。
開発時の環境は BepInEx 6.0.0-be.793、Unity 2022.3.62f2、Steam ビルド 25821321 です。

1. BepInEx 6 (IL2CPP) をゲームフォルダに入れ、一度ゲームを起動して終了する。
2. `Nonand2Portraits.dll` を `<ゲームフォルダ>\BepInEx\plugins\` に置く。
3. 画像を用意する（次の節）。
4. ゲームを一度起動して終了すると、`<ゲームフォルダ>\BepInEx\config\` に設定ファイルができる。
5. 割り当てファイル `nonand2.portraits.txt` に、どのキャラをどの画像にするかを書く（その次の節）。

外すときは、この DLL を削除します。

## 画像の置き方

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

## 割り当てファイル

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

## キー

| キー | 内容 |
| --- | --- |
| `F6` | 割り当てファイルを読み直す |
| `F7` | 調整モード ON/OFF |
| `F8` | プレビュー：割り当て済みのキャラを、会話を始めずにその場に表示する。押すたびに次のキャラ、最後の次で消える |

**調整モード（F7）中のキー**（対象は、いちばん最近表示された差し替え中のキャラ）

| キー | 内容 |
| --- | --- |
| `,` / `.` | いまの表情に使う画像を、前 / 次の 1 枚に変える |
| `Backspace` | いまの表情の画像を「自動」に戻す |
| `←` `→` `↑` `↓` | 位置を動かす（`Shift` を押しながらで速く） |
| `PageUp` / `PageDown` | 大きくする / 小さくする（上の端を基準に伸び縮みします） |
| `Tab` | 対象を、画面にいる別のキャラに変える |

変えた内容は、割り当てファイルに自動で書き込まれます（`scale` `x` `y` `face.<表情名> = <ラベル>`）。
キーは `F6` `F7` `F8` だけ設定ファイルで変えられます。

### 表情の対応について

ゲームの表情は「表情名」（多くは `0`～`50` くらいの番号、キャラによっては `smile1` などの単語）で指定されています。
この MOD は、それを画像セットの 1 枚に対応させます。

- **自動の対応は、意味を見ていません。** 番号 n → 名前順で n 番目の画像（枚数を超えたら最初に戻る）、
  `normal…` と `noface` → 1 枚目、ほかの単語 → その単語ごとに決まった 1 枚、という機械的な割り振りです。
  ゲームで笑っている場面に、笑顔の画像が出るとは限りません。
- 合わせたいときは、その表情が出ている場面で調整モード（F7）にして `,` `.` で選びます。選んだ結果は保存され、
  同じキャラの同じ表情名に、次からその画像が使われます。
- プレビュー（F8）は、体 `1`・表情 `0` の状態を表示します。位置と大きさを合わせるのに使えます。

## 設定ファイル

`<ゲームフォルダ>\BepInEx\config\nonand2.portraits.cfg`

| セクション | 項目 | 既定値 | 内容 |
| --- | --- | --- | --- |
| General | `Enabled` | `true` | `false` で差し替えをやめる |
| General | `ImageFolder` | （空） | 画像フォルダ。空なら `BepInEx\plugins\Nonand2Portraits` |
| General | `MappingFile` | （空） | 割り当てファイル。空なら `BepInEx\config\nonand2.portraits.txt` |
| General | `KeepBodies` | `CG` | この言葉（カンマ区切り）が名前に入る体は、名指ししない限り差し替えない |
| General | `CacheMB` | `768` | 読み込んだ画像に使うメモリの上限（MB）。超えると、使っていない古い画像から手放します |
| General | `ShowMessages` | `true` | キーを使ったときに画面へ短い案内を出す |
| Keys | `Reload` | `F6` | 読み直しのキー |
| Keys | `Tuning` | `F7` | 調整モードのキー |
| Keys | `Preview` | `F8` | プレビューのキー |

キーには Unity の KeyCode 名を書きます（`F6`、`Tab`、`Keypad0` など）。`None` でそのキーを無効にします。

## 動作確認の状況（0.1.0）

- **確認したこと**（タイトル画面でのプレビュー）：差し替えた画像が表示されること、元の立ち絵に合わせた大きさと位置になること、
  調整モードの表情切り替え（`,` `.`）と大きさ・位置の変更、変更が割り当てファイルに保存されること、8 キャラ分のプレビューでエラーが出ないこと。
  プレビューは、ゲーム自身の立ち絵の処理（体と表情の切り替え）を呼び出して表示しています。
- **まだ確認していないこと**：実際の会話の中での見え方（フェードイン・フェードアウト、複数キャラの並び、会話中の表情の切り替わり、
  話していないキャラを暗くする演出）、長く遊んだときのメモリの増え方、探索画面の隊長の立ち絵。
- うまく動かないときは `BepInEx\LogOutput.log` の「Nonand2 Portraits」の行を見てください。
  `... failed (n/3)` が 3 回続くと、その機能だけ止まります。ゲーム本体には影響しません。

## 注意

- 差し替えるのは **会話の立ち絵** です。戦闘中のキャラ（Spine アニメーション）、メニューの顔アイコン、1 枚絵の CG は変わりません。
- 使う画像は、自分で描いたものや、使ってよいと確認できたものにしてください。この MOD とリポジトリには、ゲームの画像も、ほかの作品の画像も含まれていません。
- ゲームのアップデートで動かなくなることがあります。キャラ名の一覧も、更新で変わる可能性があります。
- シングルプレイ用です。使用は自己責任でお願いします。
- 不具合があれば `BepInEx\LogOutput.log` の該当行を添えて [Issues](../../issues) で教えてください。

## しくみ

- ゲームは、会話スクリプトの `char_creat <名前> <体> <表情>` で立ち絵のプレハブを生成し、`YarnCharacter` という部品を付けます。
  プレハブの直下にある画像が「体」、その下にある画像が、体の上に重ねる「表情」です。
- この MOD は `YarnCharacter.Awake` と `YarnCharacter.ChangeFace` の後に動きます。表示中の「体」の画像を用意した PNG に入れ替え、
  PNG には顔が描かれているので、ゲームの「表情」の画像は非表示にします。
- 大きさは、元の立ち絵のうち実際に絵が描かれている範囲（スプライトの輪郭から求めます）と同じ高さにし、上の端と左右の中心を合わせます。
- キーは `SceneController.Update` の後で読んでいます。

## ビルド

```powershell
.\build.ps1 -GameDir 'D:\SteamLibrary\steamapps\common\nonand2'
```

- .NET SDK（8 以降）の C# コンパイラを使います。インターネットからの取得はありません。
  SDK が PATH に無い場合は `-Dotnet 'C:\...\dotnet.exe'` で場所を指定します。
- ゲームフォルダに BepInEx 6 を入れ、一度ゲームを起動してある必要があります（`BepInEx\interop` を参照します）。

## 更新履歴

- **0.1.0** … 最初の版（試作版）。立ち絵の差し替え、表情差分、調整モード、プレビュー。

## 関連

同じゲーム用の MOD です。それぞれ独立していて、片方だけでも使えます。

- [nonand2-dialog-keys](https://github.com/ymd3bro/nonand2-dialog-keys) … 会話の選択肢を数字キーで選ぶ、キー設定、敵レベルや依頼の推奨Lv の表示などのプラグイン
- [nonand2-trainer](https://github.com/ymd3bro/nonand2-trainer) … シングルプレイ用のトレーナー
- [nonand2-jp-patch](https://github.com/ymd3bro/nonand2-jp-patch) … 非公式の日本語化パッチ
- [nonand2-inflation](https://github.com/ymd3bro/nonand2-inflation) … HP やダメージをレベルに応じてインフレさせる MOD（試作版）

## ライセンス

[MIT License](LICENSE)
