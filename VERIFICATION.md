## 2026-10-27 — Terra 操作UIの誤タップ対策

## 2026-11-26 — FABLE 引き継ぎの基準

- GitHub `main` は `67ce8bd8f9f8f86dbf0965cbbc4d3eeaf1e5cde3`。ゲーム実装は [#15](https://github.com/tomooch/rogue-tactics-lab/pull/15) `aa1fc05` → [#17](https://github.com/tomooch/rogue-tactics-lab/pull/17) `ce4ffac` → [#21](https://github.com/tomooch/rogue-tactics-lab/pull/21) `ad263c6` → [#23](https://github.com/tomooch/rogue-tactics-lab/pull/23) `9e207e79abd56c0b4808b17e14bf079a46ce1dbc` の Draft 系列。Codex の変更は #23 の HEAD を親に持つ `codex/fable-gameplay` でレビューする。
- 現行試作では2方針、決定論的戦闘、任意指示、同じ盤面での探索と最大3戦の試行が動く。次の戦闘の準備は固定 fixture から始まり、HP持ち越し、端末内保存・復元、遠征の階移動は未実装。後続の敵、泉、遺物、報酬台座、階の景観と下降演出は既存の描画部品からゲームの状態・イベントへの接続が必要。
- #23 が記録した `9e207e7` の結果は Unity 6000.3.25f1、EditMode 32/32、PlayMode 28通過・撮影専用1スキップ。探索入り iOS Simulator の戦闘勝利・探索タップ・隊列移動の記録は `26fc2c0`。両コミットを区別する。関連の4 Draft に GitHub checks は0件。
- 同 HEAD の Local Mac 再実行も EditMode 32/32、PlayMode 28通過・撮影専用1スキップ、Unity 両プロセス exit 0。4キャラの原画を設定済み。初回の環境参照部材は未配置だった。NUnit の集約値 `Skipped:Ignored` により旧 `verify_hq.py` が exit 1 を返したため、実行結果の集計を修正する。
- HUD 接続変更 `a29b523` は参照部材も設定した同 Editor で EditMode 32/32、PlayMode 3/3。対象は `ReferencePartsKeepRealOwnershipAndKnownOnlyMap`、`CompanionHealthNumbersHaveRenderedGlyphsAtPhoneScales`、`JapaneseSafeAreaBattlePreservesFrozenEventsAndBothResults`。 `-batchmode -runTests -testPlatform` を使用し、PlayMode のみ3件を `-testFilter` で指定。390×844、承認ポートレート、HP数値と当たり判定、固定2戦術のイベント・ハッシュを検証した。集計スクリプトは実測XML（撮影1スキップと28通過）および失敗あり・通過0件のXMLで受理・拒否を検証。
- `7217c473ae33544bc62911a6fa0920c8aafafc91` を `HqFloorSetup.ExportIosSimulator` で書き出し、Xcode 27.0 の `xcodebuild -sdk iphonesimulator` で署名なしビルド。iOS 27.0 / iPhone 17 の Rogue Tactics G1 QA に `simctl install`・`simctl launch`。ローカルの画面OCRで「天空の遺跡」「発見 1室」、HP 18/18・10/10・12/12・16/16、「仲間に任せて戦う」を観測。Unity の画面に操作可能なアクセシビリティ要素がなかったため、この Simulator ビルドでのタップ・戦闘・探索遷移は未確認。画面画像とビルドは非公開のローカルのみ。
- 型付きイベント `cc1b289c2ae02ceeefcae3ebd5d23899b2193ac1` は EditMode 32/32、PlayMode 2/2。390×844の両戦術と既存ハッシュ、着弾時の顔の視認性を確認。守護の軽減量・守り手、挟撃・反撃・致命・過剰ダメージと勝敗を Core が解決時に付与し、表示が参照する。リプレイの直列化は既存の形式を維持。
- `a25fd51eaf3b2581e4f64f554055ea3859c2e02a` の全回帰を `tools/verify_hq.py` で実施。Unity 6000.3.25f1 の EditMode 32/32、PlayMode 28通過・撮影専用1スキップ・失敗0。Unity と集計スクリプトはいずれも exit 0。
- 表示枠の駒数対応 `4e2d33b53105ee623386db0392c1ba78fa7be8c6` は Unity 6000.3.25f1 で EditMode 32/32、対象 PlayMode 5/5。連戦・任意指示・HPの文字・既存の描画診断・探索HUDを確認。敵3体の統合検証は未実施。
- 守護線と行動順の陣営表示 `41ac7ee0880d9ee4b81e3847adae4d6df9bb3a47` は Unity 6000.3.25f1 で `JapaneseSafeAreaBattlePreservesFrozenEventsAndBothResults` が通過し、両方針の固定ハッシュとイベント列が一致。簡易守護線を有効化した構成での個別描画は未確認。
- 任意指示の対象欄 `89de76a11c2691f1a99185d806b6d49c64a6d266` は敵一覧から構築する。同 Editor の EditMode 32/32、対象 PlayMode 5/5 で2体の既存レイアウト、任意指示、連戦、HPの文字、固定2ハッシュを確認。敵3体の統合表示は後続。
- 敵3体の表示・選択 `9aa48d228651551b8c3fcc8210eea8ac52e52d78` を Unity 6000.3.25f1 の `ThreeEnemiesAppearOnBoardAndCanBeSelected` で検証（1/1）。R03 の配置・行動順と既存 G1 の敵AIを使い、390×844 の盤面、3体目のHP、行動順、任意指示の実際の当たり判定、修正1回の消費、対象のリプレイ記録を確認。初回はシート表示直後にレイキャストして盤面に当たった。既存テストと同様に描画の2フレーム後に操作すると通過。R03 固有の敵AIと見た目の割り当ては後続。
- `91fbb3c2e471aa70bde2db4b6d8db7984789e088` の全回帰を `tools/verify_hq.py` で実施。EditMode 32/32、PlayMode 29通過・撮影専用1スキップ・失敗0。敵3体の統合、既存の探索・連戦を含む。
- 方針表示の整理 `e402b7989e3651c8ade1a86bd521266773e755e0` は Unity 6000.3.25f1 で EditMode 32/32、対象 PlayMode 4/4。現行2方針の選択、カード、記録、連戦と固定2ハッシュを確認。
- HP引き継ぎと再挑戦 `ea7a7d3ee89a1f182c1fc32504970586d6bc717f` は EditMode 34/34、対象 PlayMode 3/3。実戦後のHPを部屋定義に適用し、最大HP・配置・行動順を保持。再挑戦の初期値・不正入力の拒否と既存連戦の回帰を確認。探索からの適用と復帰・回復・泉の規則は後続。
- 中断戦闘の復元 `2d99708eeacace7620a0754794ded36c55809be1` は EditMode 37/37、対象 PlayMode 6/6。方針変更・対象変更の直後、修正残数、メモ、勝利・敗北、不正な手数を検証。リプレイの既存直列化と固定ハッシュは維持。端末内の保存・再起動からの復元は後続。
- 戦闘チェックポイントのファイル保存 `861ef48286f943b630b826fdab57ada283c067aa` は Unity 6000.3.25f1 の EditMode 43/43。ローカル一時ディレクトリで初回保存・一時ファイルからの上書き・修正直後の読み戻し・最終ハッシュ・壊れたJSONと版違いの退避を実測。遠征ファイル・ゲーム起動や中断への接続・iOS/Android のファイル操作は未検証。
- 現在意図の行動理由 `d1baead12fd782c312954c138e76b14312215a0c` は EditMode 44/44、対象 PlayMode 7/7。任意指示でカードに「指示に従う」が収まること、敵3体、固定2ハッシュ、探索HUDを確認。戦闘中の他の理由の全組み合わせと実機の読みやすさは未確認。
- 保存ファイルから戦闘画面を復元する `437f09ff779f6a95b4e2a043836f898dcaa24619` は Unity 6000.3.25f1 の `DiskCheckpointRestoresPausedHudAndTerminalResult` 1/1。新しいシーンで途中HP・修正残数・表示済みイベント・再開タップ、勝利時の戦闘不能姿と探索ボタンを確認。ゲーム起動の通常導線、OS中断時の自動保存、遠征進行の保存は後続。
- `72c51b1c9cd5e5bf4ef8f7ff0230532c63771b00` の全回帰は EditMode 44/44、PlayMode 30通過・撮影専用1スキップ・失敗0。画面復元と既存の探索・連戦を含み、集計スクリプトは exit 0。
- 通常起動・中断への接続 `e2940d52a85f9e34b2ef1fe6ac4af093ad78db3c` は Unity 6000.3.25f1 の `DiskCheckpointRestoresPausedHudAndTerminalResult` 1/1。起動時に読んだ途中HPと修正残数、演出中断時の直前確定手、2戦目の部屋位置と勝利、再挑戦による旧保存の消去、開始・指示直後の書き込みを確認。探索中は直前の戦闘チェックポイントから再開する。探索の位置・地図・遠征進行の完全な保存は後続。
- `0023680a039f39491f9ce362642ac931e557051e` を Unity 6000.3.25f1・Xcode 27.0 でビルドし、iOS 27.0 / iPhone 17 QA Simulator にインストール。任意指示済みのファイルを置いて通常起動し、ローカル画面認識で「続きから」「再開」「指示に従う」と4人のHPを確認。Simulator のタップ・OS中断・書き込みは未確認。
- 探索の隊列・地図の復元 `463bd8695a7ea11f28392425cf5c7187aed9000d` は Unity 6000.3.25f1 の全回帰で EditMode 45/45、PlayMode 30通過・撮影専用1スキップ・失敗0。探索を開き直して隊列・既知セル・発見部屋・HPを確認。不正な探索位置を拒否する。探索復元のネイティブ実行は未確認。
- 勝利後の回復計算 `dcfdce2750d1f3d44e0f055d79954f007e4e13ac` は EditMode 47/47。Python と C# で同じ攻撃方針の初戦を解決し、復帰率25%なら A が10/18、50%なら14/18（どちらも共通休息25%を含む）。次戦の初期値、最大HP、元リプレイのハッシュ維持を確認。通常の連戦への適用は N4 の決定待ち。
- `bce16c85578cc1501f363839dcfdbb04abb734d7` を Unity 6000.3.25f1・Xcode 27.0 でビルドし、iPhone 17 / iOS 27.0 QA Simulator にインストール。探索保存を置いて通常起動し、探索状態、発見1室、シロの戦闘不能とHP 0/18、他3人のHP、床選択の案内をローカル画像認識で確認。Simulator でのタップ、OS中断、書き込みは未確認。
- N4 の回復を次戦に接続した `253858a3385c6a69335d5486fffcf6684988a2ab`。Unity 6000.3.25f1 の対象 PlayMode 2/2。通常の部屋挑戦でシロのHPが10/18、開始時に保存、新規シーンでリプレイ一致。入室中に開始できていた競合を修正。モバイル試遊用として有効化し、既存のEditor回帰は固定戦闘を維持。回復は次戦入室時に反映し、勝利直後の復帰演出と泉は後続。
- `c041d57` の全回帰は EditMode 47/47、PlayMode 31通過・撮影専用1スキップ・失敗0。探索への復帰を接続した `56a2ae9727e154d444c15406872b154417fc3fc9` は EditMode 47/47、対象 PlayMode 2/2。勝利後に探索へ戻ると復帰と休息を確定し、探索でHP10/18・保存後もHP10/18・次戦でも二重回復なし。起き上がりには従来の演出を使用し、同じ位置が使用中なら空き床へ復帰。実機と人の試遊は未確認。
- `d248279` の全回帰は EditMode 47/47、PlayMode 31通過・撮影専用1スキップ・失敗0。泉 `d3de17075ac27a4e331fcd1ce274206fd2b7f330` は EditMode 47/47、対象 PlayMode 2/2。既存の2戦目から3戦目への通路に泉を置き、近づくとCoreが50%（切り上げ・上限あり）を1回だけ回復。シロ10/18→18/18、再使用拒否、復元後のHPと使用済み表示を確認。回復数字には既存の表示を使用。ネイティブ操作は未確認。
- 泉を含む `9337b48f9980f7092eeb81fd43c4cb8de2bb7939` の全回帰は EditMode 47/47、PlayMode 32通過・撮影専用1スキップ・失敗0。集計スクリプト exit 0。
- 1階の通し検証 `83ca5573d6b12255876aa0dd2f4d9c99206daf2a` は `FirstFloorMatchesSimulationThroughThreeBattlesAndSpring` 1/1。画面の到達可能な床をレイキャストして移動し、挑戦・戦闘開始・探索復帰を操作。攻める方針で3勝し、Python と同じシロの入場HP18→10→15、終了時HP0→1→0、泉の利用、3戦勝利の表示を確認。報酬と階段はこの検証の対象外。
- バランス方針の Core `6b8d3bc0274ee5c31f593bdb000e3a7bfbac4857` は EditMode 51/51。シロのHP10で攻める相当、9・8で慎重相当。既存の第3戦を同条件で実行し、Python と同じ29手・4人生存・合計HP39。画面での方針解放は未実施。固定リプレイのIDと内容を保持。
- `f2a668e` の全回帰は EditMode 51/51、PlayMode 33通過・撮影専用1スキップ・失敗0。苔・花のAIと既存美術の接続 `ec25321b0d04d3b8de6e122a85dc4ff61b1ea91f` は EditMode 54/54（同Core）と対象 PlayMode 1/1。R03 の慎重27手・他29手と、各方針の味方HPがPythonと一致。苔と花の名前・外見の割り当て、互いに異なる標的、任意指示を確認。R03 は通常の遠征に未配置。
- 敵AI導入後 `00881f2` の全回帰は EditMode 54/54、PlayMode 33通過・撮影専用1スキップ・失敗0。2階の R01・R04・R09 の定義 `e799a3a4d9db9027d97898f6d7ee098e2bf7b39c` は EditMode 63/63。満タン開始・修正なしの3部屋×3方針で、勝敗・手数・各人の終了HPがPythonと一致。遠征の画面から2階へ降りる処理は未接続。
- 2階と3階への進行・遺物の接続は 40fa07beb61666387cef30b2863b85f0726ba48f。1階からの階移動で最大HPの50%分を回復。2階から「バランス」を選べる。2階の R01→R04→泉→R09 を経て、見張りの灯・荊棘の護符から選ぶか、持たずに進む。選択は端末内に保存し、3階の R07→R02→泉→R05 に引き継ぐ。初回用の固定順を使用し、遺物の左右も固定。
- 3階の3部屋×3方針×3遺物条件（なし／見張りの灯／荊棘の護符）の27通りで、C#とPythonの勝敗・手数・個別HPが一致。満タン開始、指示修正なし。Unity 6000.3.25f1の隔離コピーで EditMode 68/68。固定リプレイ、2マス守りと危機判定、持ち越しHPと反撃の両立を確認。
- 同Editorで40fa07bのPlayMode 4/4。390×844で階段・方針選択・戦闘開始・遺物選択と再起動・3体の敵のHP表示を確認し、着弾の白飛び検査も通過。先行c7cb760はPlayMode 32通過・2失敗・1スキップ。方針パネルを開いた同一フレームの押下と、投影リセットの引数変更で失敗したため修正し再検証。別試行で見つかった敵3体目の行動順表示も修正。40fa07bの全回帰はEditMode 68件通過、PlayMode 36件通過・1件スキップ・失敗なし。新しい階のiOS Simulator、実機、人の試遊は未確認。
- 4階の試作にR08（茸の番人）、R06（影こうもり）、R10を追加。隔離環境のEditModeは70件通過。R08では番人を狙う指示で3人から4人が生存し、影こうもりは中間の駒を飛び越えた。作業ツリーのPlayModeで3階の階段操作、4階の番人グラフィックと遺物付きチェックポイントを確認。初回に判明した4階の保存拒否は条件を修正して再検証した。 9ef03bcの全回帰はEditMode 70件、PlayMode 37件通過・1件スキップ・失敗なし。3階終了時の新規遺物、5階・ボス、実機はこの検証の範囲外。
- 3階終了時の花盾の紋・連携の輪を追加。Unity PlayMode 2件で、2階報酬の回帰、3階で2つ目を選択後の復元、4階の戦闘から効果が加わることを確認。単体C#で連携の輪による挟撃ダメージと効果イベント、および既存遺物との併用を確認。
- 5階にR03・R11・守護者を接続し、4階の末尾の朝露の雫／巡礼の鈴を追加。守護者の試作初期配置は、満タン・攻める方針で退避なし1人生存、初回退避3人、2回目退避4人。C#の固定順遠征では回復と3つの遺物を引き継いで15戦を通過し、守護者戦は2回目の退避で3人生存。Unity PlayModeの重点2件では、予告床を再表示し、退避の押下・保存・決定論的な復元、および4階への遺物持ち越しを確認。退避の理由表示が未対応だった初回失敗は修正して再実行。238e614の全回帰はEditMode 73件、PlayMode 38件通過・1件スキップ・失敗なし。実機と通しの人試遊は未確認。
- 守護者勝利を保存から復元して「新しい遠征」を押し、前の遠征セーブの消去、1階の初期状態・景観と戦闘開始を観測。守護者の退避再開と合わせ重点PlayMode 2件通過。遠征をまたぐ戦闘履歴の永続化は未実装。
- 戦闘履歴を進行セーブと別の端末内records.jsonに最新200件保存し、「記録」に新しい順で表示。Unityの重点PlayModeでは守護者を実際に決着させ、勝利の再復元で二重登録せず、新規遠征と再起動後も予想メモを1件表示した。試行IDのない旧勝利セーブは履歴へ遡及追加しない。戦闘前の同室の前回要約・部屋図は未実装。
- 05a0f43の全回帰はEditMode 73件、PlayMode 39件通過・1件スキップ・失敗なし。
- 同じ階・部屋の最新記録を戦闘前に1行で表示。長い予想は要約行では短くし、記録画面には全文を残す。戦闘開始時の駒配置を履歴に保存し、既存の同規則の履歴は現在の部屋定義から初期配置を表示する。旧規則の履歴は図を再構成せず「昔の規則での記録」と表示。10件ずつ閲覧。Unity 6000.3.25f1の隔離コピーで履歴の選択・ページ・配置図と新規遠征を含む重点PlayMode 2件が通過。
- C#の通し検証で、発見済みの床だけを移動先に指定して泉5つ・階段4つに到達し、回復・遺物を持ち越して全15戦を突破した。守護者の退避は2回目の予告で使用し、3人生存。Unityのタップによる全階通し、実機、人の試遊とは別の証拠。
- 全滅を保存から復元し、入階時のHP・遺物を保ったまま階の最初へ戻る操作と、戦闘前セーブへの更新を観測。初回の試行で全滅時の地図復元と、旧セーブの追加フィールドが空配列として読まれる問題を検出し修正。隔離コピーのUnity重点PlayMode 3件（敗北復元と再挑戦、履歴、守護者からの新規遠征）通過。旧セーブで入階時のHPを復元できない場合は、保存されている戦闘から再試行する。 af96869の全回帰はEditMode 73件、PlayMode 41件通過・1件スキップ・失敗なし。
- 32679d5ffc557bc7941dc92c8d71620d7ce89785 の iOS Simulator向けIL2CPP書き出しとXcode 27.0署名なしビルドが成功。iOS 27.0のRogue Tactics G1 QAへインストールして起動し、1階G0を実際に操作して守る方針で勝利・4人生還、固定ハッシュ e6f35225 を確認。「記録」をスクロールし初期配置図を表示。「もう一度試す」後とアプリ再起動後に戦闘前の「前回 守る・勝利」を観測。端末内records.jsonは1件で、5×5の初期配置を保持。画像はオーナーローカルのみ。このビルドにはaf96869の全滅後の階やり直しは含まれず、Simulatorでの全15戦通し・実機・人の試遊は未確認。
- 全滅後に「遠征をやめる」を追加。Unity重点PlayMode 2件で、終了を取り消すと進行が残り、確定すると進行だけが消えること、中断通知でも進行を再作成しないこと、履歴を保って新規遠征に入れることを確認。勝利後の新規遠征も再確認。
- 724b368のUnity全回帰はEditMode 73件、PlayMode 41件通過・1件スキップ・失敗なし。
- af96869をiOS Simulator用にIL2CPP出力しXcode 27.0で署名なしビルド。iOS 27.0の専用QA端末でC#から生成した2つのチェックポイントを使用。3階R05の全滅を通常起動で復元し、「この階の最初から」を実際に押してR07の戦闘前、入階時HP 14/11/8/7、荊棘の護符がセーブにも残ることを確認。5階の守護者の最初の予告から起動し、退避を押して1手目直後の指示を記録。アプリ再起動後に修正残り0回と再開を確認。QAの元のセーブ・履歴はバイト一致で復元。画像はオーナーローカル。全階通し・実機は未観測。
- Simulatorで残り0回でも「任意に指示できる」と表示されたため、使用済みの案内に修正。Unity重点PlayMode 2件で退避セーブの復元後の文言・退避と任意指示の非表示、全滅後の再挑戦・遠征終了を確認。表示文言の再ビルドは未実施。
- 戦闘規則の版が合わず再生できないセーブでも、入階時のHPと入階前に得た遺物が読める場合は同じ階の戦闘前へ復帰。Unity重点PlayMode 3件で、規則版が異なる3階セーブの原本退避・復帰表示・戦闘前の再保存、全滅と退避の回帰を確認。JSONの破損で入階時データを読めない場合は復元できない。 ad84670のUnity全回帰はEditMode 73件、PlayMode 42件通過・1件スキップ・失敗なし。
- 記録の表示設定から戦闘再生を1倍／2倍に切り替え、端末内の `settings.json` に保存。Unity 6000.3.25f1の重点PlayModeで、壊れた設定からの既定値復帰、実際のボタン操作、再起動後の保持、手動停止、両速度で同じ表示イベント列と勝利ハッシュ `e6f35225`、2倍時の再生時間短縮を確認。守護者戦でも、2倍で最初の予告に自動停止し、予告床・退避の保存と結果を確認。高速再生時の予備動作音の省略は、効果音の接続が前提。
- `2f9434d13cbb9ecf473ce85a159e425e51dff024` を Unity 6000.3.25f1でiOS Simulator向けに書き出し、Xcode 27.0 (27A266a) で署名なしビルド。iOS 27.0の専用QA端末で「記録」→「表示設定」→1倍から2倍の切り替えを実際に操作し、端末内設定への保存と、アプリ終了・再起動後の2倍表示を確認。2倍のまま1階初戦を勝利まで進め、実行ログで `ProtectAnchor` の固定ハッシュ `e6f35225` を確認。1倍へ切り戻し、表示と保存値を確認した後、QA端末の元の進行・履歴・設定を復元した。画像はオーナーローカル。実機、全階通し、人の試遊は未確認。
- `2f9434d` のUnity全回帰は、作業差分なしでEditMode 73/73、PlayMode 43通過・撮影専用1件スキップ、失敗なし。
- 「演出を減らす」を描画負荷の設定とは独立して追加。初回はOSの設定を参照し、ユーザーが切り替えたあとは端末に選択を保存する。着弾は輪のみ、ヒットストップと人物のオーラを省き、髪・外套の二次揺れと数字の拡大を止め、装飾の粒を抑える。Unity 6000.3.25f1の重点PlayMode 3件で、設定の再起動後の保持、粒の減少と数字の大きさ、通常・1倍と軽減・2倍の表示イベント列とハッシュの一致、守護者の停止・退避、通常演出の白飛び回帰を確認。OSの初期値反映はSimulatorとAndroidで未観測。
- `4d71783` のUnity全回帰は、作業差分なしでEditMode 73/73、PlayMode 43通過・撮影専用1件スキップ、失敗なし。
- `4d7178302ba0b851e1fba6c09e6c51d0ec804f92` をUnity 6000.3.25f1でiOS Simulator向けに書き出し、UIKitブリッジを含めXcode 27.0で署名なしビルド。iOS 27.0の専用QAで、OS設定が切かつアプリ設定ファイルがない初回にゲーム側も切と表示すること、手動で入にすると保存されること、アプリ終了・再起動後にも入と表示することを実際に確認。検証用に作ったアプリ設定を除去し、元の状態に戻した。OSが入の初期値とAndroid実行は未確認。画像はオーナーローカル。
- 「戦闘前に予想メモを表示」を追加。初期値は切で、従来どおり記録から入力できる。入にすると、戦闘前に任意の入力欄が開く。Unity 6000.3.25f1の隔離worktreeで重点PlayMode 3件を確認。ONの再起動後の保持、欄の実タップ到達、方針を見直しても入力したメモが残ること、戦闘開始とチェックポイントへの記録、および既存の画面・キーボード回帰が通過。端末の日本語入力は未観測。
- 効果音の初回接続。設計05の26キューを44.1kHzのモノラル波形として起動時に合成し、8本の再生枠を使用。表示中のCoreイベントに合わせて再生し、守護時は対応する着弾音へ切り替える。2倍では予備音を省く。効果音の音量は0〜100で設定・保存。単体C#とUnity EditModeで波形の長さ、振幅、無音の末尾、着弾音の立ち上がり5ms以内を確認。Unity重点PlayMode 3件で、音量33の再起動後の保持、守護のダメージイベントと対応する再生キュー、既存の演出設定と予想メモの回帰を確認。環境音、その音量、触覚、実機スピーカーとイヤホンでの聴感は残る。
- 予想メモ `e09b93e` のUnity全回帰はEditMode 73/73、PlayMode 44通過・撮影専用1件スキップ。効果音 `8b9837d` はEditMode 74/74、PlayMode 45通過・撮影専用1件スキップ。両方とも作業差分なし、失敗なし。
- 環境音を接続。4秒の風と水を合成し、探索では鳥、守護者の予告停止では鼓動を鳴らす。戦闘への移行で風を弱め、命中時は120ms環境音を下げる。効果音・環境音の音量は個別に保存。初回波形検査で風のループ境界の段差を検出し、200msのクロスフェードの始点を末尾サンプルと揃えた。Unity 6000.3.25f1の重点EditMode 3件、PlayMode 3件通過。風・水のループ端点、効果音33と環境音25の独立保存、守護命中時の減衰と復帰、勝利後の実操作で探索へ移行した際の風と鳥、守護者予告停止中の水と鼓動を確認。実機での聴感は未確認。
- 環境音版 `796dc0819e8f6e7588a8b8a49ddc740b5a7998e9` を Unity 6000.3.25f1 でiOS Simulator向けに書き出し、Xcode 27.0で署名なしビルド。iOS 27.0の専用QAで効果音を34、環境音を25に実操作で変更し、別々の保存と再起動直後の表示を確認。1階の初戦を実操作で勝利まで進め、固定ハッシュ `e6f35225` と勝利画面を確認し、「先へ進む」で探索へ遷移した。QA端末の進行・設定・履歴は復元済み。実機での聴感は未確認。
- `8b9837d08fdbfd6a6627d1eb01955ab3e92cfb4b` をUnity 6000.3.25f1でiOS Simulator向けに書き出し、Xcode 27.0で署名なしビルド。iOS 27.0の専用QAで音量を実タップで35に変更し、アプリ終了・再起動後の同じ表示と保存値、戦闘前のメモ欄の表示を確認。日本語キーボードの通常タップと完了で入力したかなが、戦闘開始時の `battle.json` に残った。別試行の自動キー入力ではUIKitの候補表示が範囲外アクセスで例外終了した。通常タップで再起動後に完走した範囲は、単かなの入力・確定・戦闘セーブまで。QA端末の元の進行・設定・履歴を復元した。実機のIME変換と聴感は未確認。
- 触覚のオン／オフを追加し、初期値はオン。戦闘開始・指示の確定・退避・遺物取得と、画面に現れた命中に接続。Unity 6000.3.25f1の重点PlayMode 3件で、オフ操作の再起動後の保持、音量と戦闘再生、メモと退避の回帰を確認。iOS Simulator SDKでObjective-C++の構文確認を通過し、インストール済みAndroid SDKで使用メソッドの署名を照合。端末で振動することと強度の体感は未確認。
- 環境音 `796dc08` と触覚 `6edf06b` をそれぞれ作業差分なしで Unity 6000.3.25f1 の全回帰にかけた。各版とも EditMode 76/76、PlayMode 45通過・撮影専用1件スキップ、失敗なし。
- 触覚版 `6edf06bd9d247333ed5e79304e69445fffc0c483` を Unity 6000.3.25f1 でiOS Simulator向けに書き出し、UIKitブリッジを含めXcode 27.0で署名なしビルド。iOS 27.0の専用QAで触覚を切に変更し、再起動後の表示と保存値を確認。入に戻した状態で1階初戦を実操作で勝利まで進め、固定ハッシュ `e6f35225` と勝利表示を確認。QA端末の進行・設定・履歴は復元済み。実機での振動と聴感は未確認。
- 守護者の2回目以降の予告で自動進行中に退避を押せなかった問題を修正。初回予告で自動停止し、以後は画面に出た予告の間に退避を受け付ける。演出中の押下は行動の区切りで適用し、修正1回を消費して次の行動前に保存する。Unity 6000.3.25f1のPlayModeで旧実装のボタン非表示を再現し、修正後に初回予告と2回目の退避・再起動の2件が通過。最新Coreの単体実行では指示先の変更なしで全15戦を突破し、守護者の2回目に退避して3人生存。画面から通した実測は次の項目を参照。
- `691ce5c8497066d6aa5ebb788f647b438b131880` に今回収録したテスト差分を適用し、Unity 6000.3.25f1のPlayMode `FiveFloorExpeditionThroughDisplayedControls` を390×844・戦闘2倍速で実行。1/1通過、約8分19秒。ボタンと床のレイキャストを確かめてから操作し、1階開始から15戦の勝利、泉5回、遺物選択3回、階段4回と各入階時セーブ、4階のシーン再起動後の遺物2個を確認。5階の守護者は初回予告で停止し、2回目の予告中の退避を1回消費して3人で勝利。再遠征ボタンの表示を確認。同じ方針・泉・遺物・退避を再現した純C# Coreと15戦すべての結果ハッシュが一致し、最終戦は `787b222a6ae6ae060c3a55ddbca9872ae9023275d19b7362de6d1f312f0333ac`。
- 通し検証の再実行はピン留めUnityの実行ファイルを `$U` に指定して、リポジトリルートから `RT_VERIFY_EXPEDITION=1 "$U" -batchmode -projectPath "$PWD/unity" -runTests -testPlatform PlayMode -testFilter FiveFloorExpeditionThroughDisplayedControls -testResults /tmp/rogue-five-floor.xml`。Unity初回import時に隔離worktreeの `PC_RPAsset.asset` が自動更新された。検証結果はこのEditor環境で観測した範囲。
- 守護者の退避修正版 `691ce5c` のUnity全回帰は作業差分なしでEditMode 76/76、PlayMode 46通過・撮影専用1件スキップ、失敗なし。
- iOS 27.0専用QAで `1d7add2fcc33946027bc85d44fe31fbe9dbb735a` をUnity 6000.3.25f1から書き出し、Xcode 27.0の署名なしビルドを実行。5階の保存を用いて初回予告の退避・再開表示を確認。別試行で2回目の予告直前に再開し、一時停止ボタンと退避の同時表示を確認して実タップ。入力は行動のステップ15で退避1回として保存された。初回の自動操作はウィンドウにフォーカスがなく利用できず、フォーカスと予告の表示を確認して再試行した。勝利時のハッシュ `fdf36a1403a3ec8e9433dbd4d2c5d87b7b4ab67e70f7333e48e1cfa5df9b45c2` は同じ保存内容を再現したC# Coreと一致。起動し直して1人生還の表示、再遠征ボタン、退避1回の保存と重複しない戦闘履歴を確認。QAの進行・設定・履歴は復元済み。
- 盤の中央が402×874で54.1%に留まることを再現。必要な画面ではカードのHPの棒と数字を同じ行に置き、承認済みの顔の表示寸法を維持した。Unity 6000.3.25f1の重点PlayMode 3件で、中央の表示領域が390×844で55.3%、402×874で55.5%、375×667で57.3%。3サイズでHPの棒と数字の非重複、方針・記録・触覚への操作を確認。既存の戦闘結果2件と音量・触覚の保存も通過。
- 画面修正版 `79efc577976f9a61a02c572723f240c33a7e67b2` をUnity 6000.3.25f1でiOS Simulator向けに書き出し、Xcode 27.0で署名なしビルド。iOS 27.0のiPhone 17専用QA（402×874pt、1206×2622px）で、準備画面の案内帯の下端と仲間カードの上端を実フレームから測定し、中央の盤は55.64%（1459/2622px）。4人のHP数字を1行で確認し、触覚の切り替えと「敵へ攻める」の選択を実操作で保存。1階初戦は3人生還で勝利、固定ハッシュ `85770bb4` と一致し、戦闘履歴1件と「先へ進む」からの探索表示・保存を確認。QAの進行・設定・履歴は復元済み。
- 画面修正版 `79efc57` のUnity 6000.3.25f1全回帰は作業差分なしでEditMode 76/76、PlayMode 47通過・撮影専用と任意の全5階通し各1件スキップ、失敗なし。全5階通しの独立した実行結果は上記参照。
- 戦闘カメラを探索18.75、準備15.0、行動中13.5に接続し、勝利後は15.0へ戻す。各巡の追従は盤中心から最大1.0で、守護者の危険床が出ている間は固定。行動前の移動が終わるまで次のCoreステップを保留し、「演出を減らす」では目的の位置・幅に即時切り替える。Unity 6000.3.25f1の重点PlayMode 4件で、カメラ移動の一時停止とステップ0保存、追従中のステップ保持、両方針の固定ハッシュ、階の移動、守護者の2回目の予告中の退避を確認。追従検査の初回設定は生存駒の範囲が不変だったため、純C#で範囲が変化する「敵へ攻める」を選んで再実行した。
- 戦闘カメラ版 `2680e8dccac5df3d4c97faad8415980705a3f7de` を Unity 6000.3.25f1 でiOS Simulator向けに書き出し、Xcode 27.0で署名なしビルド。iOS 27.0のiPhone 17専用QAを1倍速で実操作。準備時の地形の特徴点と各フレームを比較した倍率は、戦闘中約1.11、勝利後約1.00、探索時約0.80。1階初戦は4人生還で固定ハッシュ `e6f35225` と一致。「先へ進む」で探索へ遷移し、再起動後も探索表示と倍率を復元、勝利履歴は1件を維持。QAの進行・設定・履歴は復元済み。フレームと計測ログはオーナーローカルに保存。
- 戦闘カメラ版 `2680e8d` で全5階通しを有効化した全回帰は EditMode 76/76、PlayMode 48通過・1失敗・撮影専用1件スキップ。全5階の通し自体は15勝し、以前のUI通しと全15戦のハッシュが一致。別の `SameFieldBattleHandoffTouchTravelPauseDiscoveryAndRetry` で、勝利カメラが戻る途中に探索へ進むと中間位置が探索の起点に残る欠陥を確認。探索の起点を盤中心の勝利位置に揃え、探索時の横幅は18.75に固定。Unity 6000.3.25f1で、移動中に先へ進む経路、8部屋の巡回・停止／再開・再挑戦、勝利カメラが戻り切ってから進む経路の重点PlayMode 2件が通過。
- 探索移行修正版 `323142424212e93647becea23a85e947e5b2865b` をUnity 6000.3.25f1から書き出し、Xcode 27.0で署名なしビルド。iOS 27.0のiPhone 17専用QAで1倍速の初戦を勝利し、勝利記録を観測した0.290秒後に「先へ進む」のネイティブ入力を送信。探索への移行・入場セーブを確認。演出後に移行した `2680e8d` の探索フレーム、および今回の再起動直後の探索フレームとの地形照合は、どちらも平行移動0、倍率約1.00。固定ハッシュ `e6f35225` の勝利履歴1件も保持。初回は撮影を待って押下が遅れたため、撮影と入力を並行にして再試行した。QAの進行・設定・履歴は復元済み。
- 探索移行修正版 `323142424212e93647becea23a85e947e5b2865b` は作業差分なしで、全5階の通し検証を有効にした Unity 6000.3.25f1 の全回帰を通過。EditMode 76/76、PlayMode 49通過・撮影専用1件スキップ、失敗なし。前回失敗した勝利から探索への移行、8部屋の巡回、停止・再開・再挑戦が通過。全5階15勝の結果ハッシュは前版のUI通しと全件一致。実行結果とXMLは確認時の一時領域に記録され、一時領域の消去後は再参照できない。
- Androidのローカル検証用APKは、ゲーム部分 `f1bc41bb657ca3e56d0e02d51edfc054c0a3ba0f` と今回の `HqFloorSetup.BuildAndroidDevelopmentApk` でUnity 6000.3.25f1から生成した。Android Gradle Plugin 9.0.0・SDK 36.0.0で組み立て、実ファイル75,776,706バイト、SHA-256 `2279d9ee1591029b3f85082d987c23272f826ef50a4d0f396fc9b85f82fd0a54`。マニフェストで `com.tomooch.roguetacticslab`、縦固定、最小API 25・ターゲットAPI 36、開発用設定を確認。APKの中身でarm64-v8aのUnityとIL2CPP、ゲームデータを、`apksigner` でデバッグAPKのv2署名を確認。初回は生成と署名検査に成功した後、検査側がSDK 36の `minSdkVersion` 表記を誤読して終了1。出力を修正した検査に通し、リポジトリの入口でも再生成して同じ検査を通した。接続したAndroid端末・エミュレーターは検出されず、起動・入力・日本語表示・保存再開は未観測。APKと証拠はオーナーローカル。
- Android開発用APKの再生成はリポジトリルートから `(cd unity && "$U" -batchmode -quit -projectPath "$PWD" -buildTarget Android -executeMethod RogueTactics.Editor.HqFloorSetup.BuildAndroidDevelopmentApk)`。出力は `build/RogueTacticsLab-qa.apk`。
- 保存先をテスト用のディレクトリで塞ぐと、起動時の読み込み失敗と戦闘開始後の書き込み失敗の表示が通常のHUD更新で消えることをUnityで再現。保存エラーは次の成功まで残し、遠征終了の確認とその操作固有のエラーは既存の表示を優先する。Unity 6000.3.25f1の重点PlayMode 4件で、読み書き不能の間も戦闘が進むこと、保存先の復旧後に表示が消え次の保存が読めること、別シーンで保存のステップとハッシュを復元できることを確認。既存の破損セーブからの入階時復元、敗北時の階再挑戦、戦闘の中断・結果の復元も通過。
- 保存警告修正版 `950b3e914a3b247ff57defa708ef6ebb7032d9dc` を Unity 6000.3.25f1 の `HqFloorSetup.ExportIosSimulator` と Xcode 27.0 でビルド。iOS 27.0のiPhone 17専用QAで `battle.json` を一時的に空ディレクトリで塞ぎ、起動直後の読み込み警告を確認。XCUITestの画面座標タップで1階初戦を始め、書き込み警告の間も金の番兵の攻撃と守護による軽減が表示された。障害を除くと警告が消え、アプリを終了して起動し直すと6手目のセーブから「続きから」「再開」を表示。「再開」を押し、14手・4人生還で勝利。履歴は同じ試行1件で固定ハッシュ `e6f35225a2e812bc9e1e12521abb2ae94546650fceb8b8e64e2bf3950718b15d` と一致。最初の自動操作は画面全体のOCRが開始ボタンを見落とし、次は再開ボタンを「再開する」と誤って期待した。画面領域を絞り、実ラベル「再開」に合わせ、同じ保存で再開以降を再実行した。修正したXCUITestで障害状態の起動から勝利までを通し直し、1件通過・失敗0。履歴の件数、固定ハッシュ、保存と履歴が同じ試行であることを再確認。検証前の進行・設定・履歴は元の状態に復元し、画像とテスト結果はオーナーローカルに保存。実機・人の試遊は未検証。
- 保存警告修正版 `950b3e914a3b247ff57defa708ef6ebb7032d9dc` を Unity 6000.3.25f1 で全回帰。作業差分なし、`RT_VERIFY_EXPEDITION=1`、`-batchmode -runTests -testPlatform`。EditMode 76/76、PlayMode 50通過・撮影専用1件スキップ・失敗0。保存障害と復旧の回帰、全5階の画面操作が通過。全15戦を勝ち、泉5回、遺物3つ、階段4回と入階時セーブ、4階で再読込した遺物を確認。守護者は2回目の予告で退避して3人生還。実行時のソースハッシュと一致する C# Core とセッションを、Unity 同梱の .NET 6.0.21 で描画なしに実行。方針・回復・遺物・退避を揃え、XMLに記録された15戦すべてと結果ハッシュが一致。最終戦は `787b222a6ae6ae060c3a55ddbca9872ae9023275d19b7362de6d1f312f0333ac`。XML、実行ログ、照合用コードはオーナーローカル。
- 味方の表示名・承認済み原画とパペットの枠・役割・色・トリミングを表示用の名簿に集め、カードと指示欄を現在の編成から構成。方針の担当は Core を参照する。実装 `e40ad1e17262df6a53b235413689d8b96a2132c3`。Unity 6000.3.25f1 で EditMode 76/76。重点 PlayMode では3人のカード・HP・承認原画・方針・指示、4人の既存操作と両方針の固定ハッシュ、敵3体、通常遠征の敗北からの復元と階段移動など7件が通過。1人の単独戦闘で全滅すると遠征終了が現れることを旧条件で再現し、単独戦闘を遠征の終了・階の再挑戦・階段移動の対象から外した。再試行では結果HUDが描画される次のフレームで押下し、同じ編成へ戻ることを確認。描画なしのC#実行は前版と全15戦の結果ハッシュが一致。全5階を含むUnity回帰とiOS Simulatorのビルドを開始。
- 名簿変更版 `e40ad1e17262df6a53b235413689d8b96a2132c3` を Unity 6000.3.25f1 で IL2CPP 書き出し、Xcode 27.0 で署名なしビルド。iOS 27.0のiPhone 17専用QAにインストールし、XCUITestの座標タップと領域別OCRで、シロ・ミャル・ガル・モモのカード順、モモの方針画面、「敵へ攻める」の選択、1階初戦の3人生還を確認。XCUITest 1件通過。セーブと履歴で同一試行、方針、14手、固定ハッシュ `85770bb4c9e2c4cd5247a515e15bbdb3995dd6d20d4f44917fae832c109c9c2e` を照合。インストール時にデータコンテナが移り、検証側は旧パスの一致から中身の一致へ切り替えた。元の進行・設定・履歴を復元。素材・画面と実行ログはオーナーローカル。Simulatorでの全5階通し、実機、人の試遊は未実施。
- 名簿変更版 `e40ad1e17262df6a53b235413689d8b96a2132c3` の Unity 6000.3.25f1 全回帰。作業差分なし、`RT_VERIFY_EXPEDITION=1`、`-batchmode -runTests -testPlatform`。EditMode 76/76、PlayMode 52通過・撮影専用1件スキップ・失敗0。3人編成の実操作、1人の単独戦闘からの再挑戦、全5階の通しがいずれも通過。前版 `950b3e9` の全回帰、および名簿変更版の描画なしC#通しと、15戦すべての結果ハッシュが一致。守護者戦は2回目の予告で退避し、3人生還。最終戦のハッシュは `787b222a6ae6ae060c3a55ddbca9872ae9023275d19b7362de6d1f312f0333ac`。XMLと照合記録はオーナーローカル。
- 敵外見の接続 `17a43e21857a53b91c01b13604cc0595cfdab941`。部屋定義の種類と外見差分を盤の駒、着弾色、行動順、指示欄で共有。既存33体の外見差分は旧版と一致し、戦闘・保存・リプレイの形式は不変。旧表示で、標準色の番兵に ID `Y` を割り当てると碧の位相になることを PlayMode で再現。修正後は金・碧の位相、着弾色、描画マテリアル、行動順の記号、指示欄の名前を確認。初回、マテリアル色の完全一致が丸め誤差を拾い、差0.001未満の色比較で再検証した。Unity 6000.3.25f1 の EditMode 76/76、後半階の敵表示・既存の両方針を含む重点 PlayMode 6件通過。描画なしC#で前版と全15戦のハッシュが一致。IDのみを受け取る旧検証用の表示は互換用に維持。全件実行で EditMode 76件、PlayMode 53件が通過。失敗0件、キャプチャ専用1件をスキップ。画面操作で通した全5階15戦の結果ハッシュは、前版Unityと同じコミットの描画なしC#の双方に全件一致。5階ボスは `787b222a6ae6ae060c3a55ddbca9872ae9023275d19b7362de6d1f312f0333ac`。同じコミットでUnityのiOS Simulator出力とXcodeビルドが成功。iOS 27のiPhone 17 Simulatorで1階初戦を開始し、指示欄の番兵2体（金HP16・碧HP14）を照合。「やめて任せる」をタップ後、14手・4人生還・勝利履歴1件で初戦ハッシュがC#と一致した。最初のXCUITestはOCRが「番兵」を「番丘」と誤読して失敗。再試行は既知の誤読とHPを組み合わせて2体を識別し、正確な表示文字列はUnityで別途確認。端末の元のセーブ・設定・履歴を復元照合済み。
- 遠征履歴の復旧 `31aa55b`。Unity 6000.3.25f1 PlayModeで、5階ボス勝利時に履歴の保存先を塞ぎ、新しい遠征へ移動。修正前はストアを作り直すと予想と勝利が欠落。修正後は履歴・勝利・敗北の関連4件通過。破損した履歴原本の保全、復旧後の旧記録との順序、書き込みと一時記録削除の間で中断した場合の重複防止を検査。さらにテスト専用の操作でUnityを2回別プロセスとして起動。1回目の終了時に戦闘チェックポイントは消去済みで未保存履歴だけが残り、保存先の障害を除いた2回目の記録画面でボス戦の予想と勝利を復元。履歴1件、結果ハッシュ `8f25154f588fb2fe3a3cc16cd9f7e3f779e0a219ae3b4447889d7c7f4c0dd13a` が一致。端末内の一時記録も書けない間のプロセス終了は回復対象外。今回の実行対象はEditor。
- Local Mac では同じ Unity patch と iOS / Android モジュール、Xcode 27.0、iOS 27.0 Simulator を確認。iPhoneの接続と既存アプリのビルド5を読み取り専用で確認。別IDのQA版に使える既存開発プロファイルにこの端末は含まれていなかった。今回のリビジョンの実機インストール・動作は未確認。原画・派生・撮影データは所有者のローカル環境に保持する。
- [DECISIONS](design/DECISIONS.md) B1〜B15 と最新の Human 指示を実装方向として参照する。例えば3方針とHP持ち越しは採用済み。1階でのバランス解放、倒れた仲間の復帰条件、射程は未決。 [AGENCY](design/overall/05_AGENCY.md) の提案、人の試遊で評価する仮説、Core の現挙動をそれぞれ区別する。
- 先に S1-0 の固定前提を除き、実際の1階を探索・連戦・進行・再開まで通してから2〜3階、4〜5階へ進む。既存戦闘のハッシュと390×844の表示を回帰確認する。未決事項は依存する箇所を保留し、独立した作業を続ける。

実行source `e12bbb013e5af88aeec28901f62eac01e558f0db`。開始・探索のアイコンと文字をまとめ、勝利後の探索を旧停止位置から分離。Unity 6000.3.25f1 Edit21/21、Play12/13（既存step0 sprite矩形重複FAIL、今回B/A・前回X/C）、探索4/4、両固定hash一致。旧停止位置の境界と勝利を跨ぐ押下はEditor Input Systemで検証。fresh iOS27 QA Simulatorで開始・停止・再開・勝利後3位置tap・探索遷移を実観測。source63 SHA一致。実iPhone/Human/新TestFlightは未検証、R2 V0 FAIL。詳細は [操作UI review](evidence/hq-ref/transport-ui-review.md) と [実行証拠](evidence/hq-ref/transport-ui-evidence.json)。

# 現在の実装・検証状況

## 2026-10-26 PR21: フィールド追加を保留し、4人のカードUIを改善

Human最新指示によりfield造形の追加を止め、baseline befbd86から4人の顔/名前/役割/表示済HPとモモの既存方針操作の見せ方だけをA→実描画/敵対review→Bへ修復。root/Astraの実画像比較で顔の識別・名前の背景依存解消・非操作の役割とモモだけの操作表示の分離を局所改善と判断。カード144px/操作領域/既存flowを維持、Art/Core/scenes不変。

候補Bの全検査はUnity6000.3.25f1 Edit21/21・Play12/13・探索4/4。fresh Simulator292fc822の実操作で、シロ死亡時に「戦闘不能」が切れ反撃記号が残る欠陥を検出。全幅statusと記号非表示へC修復し、Attack終端の幅/意味/記号回帰とcaptureを追加。新全検査もEdit21/21・Play12/13・探索4/4、baselineと同じstep0 X/C全sprite矩形重複のみFAIL、緩和なし。両fullhash/既存操作/source232files維持、64fresh390×844。portrait比率・文字横fit・死亡表示の新検査PASS。修復版native d3f98498はexport/build各0・生成4設定復元/unexpected0。専用QA iOS27.0へ実install/launchし、顔から方針→Attack→一回Start→全文status/0HP/記号消失・3人生存→記録→Retryで顔/HP/役割/操作枠復帰を観測。new Attack fullhash一致/Exception行なし。最終nativeのProtect/pause/IME/メモ/page/全8室は未再検証。全検査/native各232files SHA不一致0。R2全体V0 FAIL/Human/実iPhone未評価、新TestFlightなし。[比較・敵対review](evidence/hq-ref/companion-cards-review.md) / [exact source/結果/画像SHA](evidence/hq-ref/companion-cards-evidence.json)。

## 2026-10-26 PR21: 原画由来の石造部材一個

Humanは広域自律行動を後回しにし、パーツ制作を優先。baseline ae3507eから原画UV/編集可能輪郭で右手前の部材をA→Bの花帯棄却→元領域精査→C石塊→D輪郭/接触修復へ実制作・実Unity390×844比較。rootと実画像を閲覧したAstraはDをこの位置の装飾石一個として局所保持推奨。方向限定の2.5D部材であり、汎用3Dモデル/全体R2完成ではない。

最終全検査はUnity6000.3.25f1、Edit21/21・Play12/13・探索4/4。baselineにもあるC/X全sprite矩形重複だけFAIL、検査・テスト不変。両full固定hash/全8室/既存操作を対象検査で確認、source/保護9ファイル不変、71fresh画像。fresh native export/build各0・生成4設定復元/unexpected0。binary498d461fをQA iOS27.0へinstall/launchし、実CUAで初期→自動Protect→4人生還→同HP探索→南西移動/到着を観測。new native fullProtecthash一致/Exception行なし、4stillとlog保持。nativeでAttack/全8室/pause/IME/メモ/比較/retryの再実施はなし。全検査62/native232source SHA照合は不一致0。R2 V0 FAIL/Human/実iPhone未評価、新TestFlightなし。[比較・修復](evidence/hq-ref/parapet-parts-review.md) / [source・実行・画像SHA](evidence/hq-ref/parapet-parts-evidence.json)。

## 2026-10-26 PR21 candidate: reference HUD, automatic battle, southwest exploration

Human requested faithful graphical information parts, the reference's upper-right current-floor axis, consistent text spacing, actual south/west terrain, and an automatic main flow with optional forecasting/comparison. Codex implements; three actual Astra advisers reviewed images/source in bounded roles. This remains a Draft experiment, not an accepted fun/visual direction or completed G2 floor.

Current candidate runs on Unity6000.3.25f1. Final Editor verification: Edit21/21, Play12/13, including all4 exploration/real UI flows. The unchanged original whole-sprite-quad separation test fails at step0 X/C; no tolerance relaxed. Both frozen G1 hashes, initial5x5/6actors/2enemies, event/HP/death projection, pause/resume, optional120-character memo/keyboard layout, record comparison/paging/retry, eight-room known-only traversal/negative coordinates/constant camera scale pass in their recorded tests. Raw job exit2 remains a failure, not an all-green report. Source/approved private assets are guarded unchanged during execution. Fresh63 Unity captures are private.

Observed repairs: one primary entrust action runs the existing full battle, victory/survivors lead to exploration; Momo card owns policy, memo/comparison/retry live in record. No forced prediction or per-turn acceptance. Actual lower/left starting ground connects to two new rooms, with old interior rim/water removed. Record body no longer overlaps its page controls; opaque local cards/record panels remove terrain-dependent background variation (same5 background points: maximum RGB difference22–28 before,0 after). Full R2 V0 remains FAIL: outer cliff seam, broad repetitive field and whole-sprite overlap are unresolved. Runtime source `5f67629b9952defece734a6bdab32eaeaf833932` is bound to all51 frozen source files with zero mismatches. Final native export/build each exit0; four generated settings restored, unexpected0. Binary dd892e63 was actually operated: long memo -> Momo policy change -> single-start automatic Attack -> victory3alive/full frozen hash -> saved record Down/Up -> Retry initial state. Earlier403 binary proved Protect/Attack, pause/resume, southwest movement and kana confirmation, but lost a memo on policy change; that failure was repaired and regressed. Earlier binary observations are not transferred to final dd892. No new TestFlight upload, physical-iPhone or Human-fun result. Exact trial history/status/source manifests: [reference-hud-evidence.json](evidence/hq-ref/reference-hud-evidence.json), [review](evidence/hq-ref/reference-hud-review.md).

accepted implementation は常に actual GitHub `main` HEAD。[PR #4](https://github.com/tomooch/rogue-tactics-lab/pull/4) は merge 済みで、historical Web v0 は retired 済み。main に Web runtime / npm harness / Pages workflow はない。Unity Stage 0はPR #5でmainへmerge済み（G1 baseline `ab9fa5dc729dcea07f8680e7b22544627c5e5bed`）。

[PR #5](https://github.com/tomooch/rogue-tactics-lab/pull/5) はmerge済み。以下はmerge前の実行対象revisionのhistorical evidence。Stage 0 の実行済み evidence は **pending HEAD `6a0879e8877cf0717d2ac5019a923ea11fbbd0af`** に紐付く。以下はその revision の Local Mac evidence であり、accepted main、実機、人の試遊の成功へ読み替えない。docs status sync は [Design Office comment](https://github.com/tomooch/rogue-tactics-lab/pull/5#issuecomment-6042899298) と最新 Human 指示により承認済み。

## Unity Stage 0 evidence（2026-10-08 JST）

- branch: `codex/issue-1-unity-stage0`
- baseline main: `daa00c50e0d43a1911b6df6d1f59eee36b797145`
- Unity 実行済み HEAD: `6a0879e8877cf0717d2ac5019a923ea11fbbd0af`
- environment: Local Mac / Apple Silicon arm64
- Unity Hub: 3.22.2
- Unity Editor: **6000.3.25f1 (e1dba0a9aba4)**。実 Editor による生成と `ProjectVersion.txt` の pin を確認。
- installed modules: iOS Build Support、Android Build Support、Android SDK & NDK Tools、NDK r27c、OpenJDK 17.0.18+8、SDK Build / Platform Tools 36.0.0、SDK platforms 34/35/36/37、command-line tools 16.0、CMake 3.22.1。
- Human 操作: Hub 利用規約の確認・同意と account sign-in。Unity Personal license 有効を確認。credential / secret は repo や command 引数に保存していない。

| 確認 | 実測結果と範囲 |
| --- | --- |
| project generation / import | PASS、実 Editor の同梱 URP template を使用、exit 0 |
| compile / asmdef | PASS、C# compile error 0。Core は `noEngineReferences: true`、Unity / Presentation 依存なし |
| EditMode | **5/5 PASS**、exit 0。整数座標の同一入力列による同一座標列、overflow、Core 依存境界、portrait 設定、URP 設定 |
| PlayMode | **1/1 PASS**、exit 0。Stage0 Scene を load し、Play Mode の frames と描画を実行。`LogAssert.NoUnexpectedReceived` PASS |
| 390×844 portrait smoke | **PASS**。実 render target で text bounds / preferred size を検証し PNG 保存。agent が画像を確認し、横方向 clipping なし |
| final worktree | clean。初回 PlayMode による URP schema 12→13 migration を保存後、上記 HEAD で両 test mode を再実行 |

Core の deterministic 検証は座標演算 scaffold の範囲。legal movement、戦闘、意図、event sequence や one-floor gameplay の検証ではない。portrait Scene は静的な基盤表示のみ。exploration input / player embodiment、resolution chunk、intent horizon は USER_DECISION のまま。party policy 最大3つは experiment parameter / prototype candidate のまま。

Editor log に非阻害の license access-token refresh と usbmuxd diagnostics が残る。license を使用した Editor 実行・test・render は成功し、C# compile error や予期しない PlayMode error は検出されていない。すべての log が無警告とは主張しない。

### 再実行と evidence の場所

Editor executable: `/Applications/Unity/Hub/Editor/6000.3.25f1/Unity.app/Contents/MacOS/Unity`。`<worktree>` は PR #5 の専用 checkout。下記を Editor の引数として使う。Scene 再生成は必要な場合だけ実施する。

```text
-batchmode -quit -createProject <worktree>/unity -cloneFromTemplate <editor>/Contents/Resources/PackageManager/ProjectTemplates/com.unity.template.3d-cross-platform-17.0.14.tgz -logFile <log>
-batchmode -quit -projectPath <worktree>/unity -executeMethod RogueTactics.Editor.Stage0Setup.Configure -logFile <log>
-batchmode -projectPath <worktree>/unity -runTests -testPlatform EditMode -testResults <results.xml> -logFile <log>
-batchmode -projectPath <worktree>/unity -runTests -testPlatform PlayMode -testResults <results.xml> -logFile <log>
```

生成 command は未生成のパスでのみ使用する。既存 checkout での通常の検証は最後の2 command を順に実行する。

Local evidence は Git 管理外の一時領域:

- `/private/tmp/rogue-stage0-jobs/tests-final/completion.json`、`stdout.log`（実行対象 HEAD と結果）
- `/private/tmp/rogue-stage0-EditMode.xml` / `.log`
- `/private/tmp/rogue-stage0-PlayMode.xml` / `.log`
- `<worktree>/unity/Logs/stage0-portrait.png`（ignored local output）

要約 evidence は PR #5 本文にも記録する。docs sync は4文書のみの変更であり、この実行済み HEAD から Unity source / assets / packages / settings / tests を変えない。docs sync 後の PR HEAD 自体で新たに Unity tests を実行したとは主張せず、Unity tree の一致を Git diff で確認する。

## 未実施 / 管理記録

- iOS / Android 実機、署名・export / build は未検証。
- CI workflow / PR checks はなし。CI 成功は主張しない。
- human play 未実施。面白さや gameplay 仮説の成立は未検証。
- one-floor gameplay と後続 pure Core gate は未実装・未検証。
- PR #5 関連の Notion Todo / review tracking は Design Office 側で同期済み（[final review comment](https://github.com/tomooch/rogue-tactics-lab/pull/5#issuecomment-6047665493) と最新 Human 指示）。新しい gameplay Decision は発生していない。新しい Tried & Learned が必要とは現時点で判断していない。Issue / PR の evidence を Notion 正本に昇格させない。

## Historical Unity audit

[PR #3](https://github.com/tomooch/rogue-tactics-lab/pull/3) は **closed / unmerged / historical audit evidence**。旧 main と Web/npm 前提のため implementation branch に再利用せず、branch は保持した。2026-10-07 の標準配置 / Spotlight 監査で Hub / 6000.3.x 未検出だった事実は historical evidence として保持する。現在の環境不足や bootstrap 停止を意味しない。

## Retired historical Web evidence

Web v0 最終 accepted snapshot は [commit `0d8a2a68c37902256f5123ef86017ce83a60a64e`](https://github.com/tomooch/rogue-tactics-lab/tree/0d8a2a68c37902256f5123ef86017ce83a60a64e)。annotated tag `archive/web-v0-final` も同 commit を指すことを確認済み。

- [当時の VERIFICATION.md](https://github.com/tomooch/rogue-tactics-lab/blob/0d8a2a68c37902256f5123ef86017ce83a60a64e/VERIFICATION.md) に11 tests、8 configurations、2026-09-22 の Pages / browser evidence を保持する。
- Web source / assets / tests / npm harness / build scripts は archive のみ。current requirement に戻さず、native runtime・実機・human play evidence に変換しない。
- PR #4 の retirement は Git diff / tree と archive 参照で検証し、merge 済み。Stage 0 branch でも Web runtime / root package.json / Pages workflow の不在を確認した。

## Pages status

Pages は **Human が Unpublish 済み**（[Human の報告](https://github.com/tomooch/rogue-tactics-lab/pull/5#issuecomment-6042899298) と今回の明示指示）。agent が公開停止操作や現在の外部設定の live 検証を行ったという意味ではない。Pages は current product / runtime ではない。

2026-10-07 の cleanup 時点で Pages API が `build_type: workflow`、source `main:/` と公開 URL を返した記録は過去の観測であり、現在の公開状態ではない。PR #4 の workflow 削除と Human の Unpublish は別操作として区別する。

## Gameplay G1 — Issue #14 / 2026-10-13

- baseline: actual `origin/main` **`ab9fa5dc729dcea07f8680e7b22544627c5e5bed`**、PR #5 merge済み。
- branch / checkout: `codex/gameplay-g1-battle` / `/private/tmp/rogue-gameplay-g1`。
- environment: Local Mac Apple Silicon、Unity **6000.3.25f1 (e1dba0a9aba4)**、URP、390×844、graphics有効のCLI。
- Scope: [Issue #14](https://github.com/tomooch/rogue-tactics-lab/issues/14)と[Design Freeze G1](DESIGN.md#design-freeze-g1--2026-10-13--issue-14)。固定1戦闘、匿名A/B/C/D。承認済みcastとは対応しない。
- Pending PR監査（変更・mergeなし）: #6 `7055394`、#8 `7767211`、#10 `7c3f2e0`、#11 `9405e1e`、#12 `47db820`、すべてOPEN/Draft。#13 animationは依存なし。

### 閉ループ中の失敗と修正

1. 初回Core importはテストの`Throws.ArgumentOutOfRangeException`がinstalled NUnitに存在せずcompile失敗。`Throws.TypeOf<ArgumentOutOfRangeException>()`へ修正。受入条件を緩めていない。
2. Core 7/7 PASS後、既存scaffoldの`EditorBuildSettings.scenes.Single()`がG1 scene追加で失敗。Stage0の保持と先頭G1を確認するテストに変更。
3. 初回実PNGは空白。Canvas rootがdefault layer0、UI cameraがlayer5のみを描画していた。rootをUI layerに統一。captureの一時RenderTexture解除で操作座標系も変わっていたため、全操作試験中390×844を維持。画像の色変化と文字pixel検査を追加し、空白を成功にしない。
4. batchmodeで進まない`WaitForEndOfFrame`は初回compile/test段階の静的レビューで見つけ、描画frameを待つ`yield return null`へ変更（この待機が実際にtimeoutしたとは主張しない）。[Unity 6000.3 API](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/WaitForEndOfFrame.html)。
5. 敵対レビューで、予想がbaseline resetで消え、条件別に結果と照合できない問題を検出。完了trialの予想・結果・SHAを条件別に保存し、Rules→Trialsで参照できるよう修正。再試行後も前trialが保持される検証を追加。
6. 実画像で役名/HPの重なりを視認。小さい二行labelとより上からのcameraへ修正。終了時の意図した`G1_RESULT`情報logはtestで明示的に期待し、予期しないerrorを無視しない。

元失敗XMLは一時領域 `/private/tmp/rogue-g1-evidence/failed-initial/`、`failed-render/`、`failed-log/`に保持。raw Editor logはlicense diagnosticsを含み得るため公開packetには入れない。

### 証拠の境界

UIのHP・位置はCore eventを順に投影し、stepごとにCore stateとの一致をassert。planのactor/target/destination/reasonはCoreが生成する。敵AIもCoreの固定target選択規則であり、Presentationで偽のダメージや回復を作らない。

テスト入力はraycastのtop hitとpointer handlerを含むagent操作。Humanの自由試遊ではない。Native Editor描画とmacOS previewの結果を実iPhone/Androidへ読み替えない。実機touch/safe area/IME、署名/store/export、Human可読性・面白さ・次の自発的変更は未検証。floor探索、relic、第二戦、correction、E提案はG2以降。

### Final G1 source / fresh-run evidence

検証済みsource commit: **`2d200ffb7769b1a286f7d0f3b8f60a4c0ecd2ee6`**。このcommitを固定して新しいEditor processでimport → EditMode → PlayMode → Mac preview buildを順次実行。exit0、Unity 6000.3.25f1。証拠追加commitはdocs/evidenceのみでUnity treeを変えない。

| 検査 | 実測 |
| --- | --- |
| import / compile | PASS / exit0 |
| EditMode | **12/12 PASS**（G1 Core 7件＋scaffold 5件） |
| PlayMode | **2/2 PASS**（G1実入力経路＋Stage0描画） |
| 390×844描画 | 7枚、空白検出・文字bounds・生存label重なり・44px以上のbutton・raycast top hitを検査。agentが実画像も確認 |
| Core/UI projection | 全stepのHP/位置がCore eventからだけ更新され、Core stateと一致。全表示eventがCore event列と一致 |
| replay / baseline | 2条件の同一初期snapshot、同条件再実行のbyte/hash一致、停止中のCore不変、予想のtrial別保持 |
| macOS preview build | PASS。既存EditorのStandaloneOSX build、Development / windowed 390×844。iOS/Android buildではない |

[evidence/g1](evidence/g1/)にfresh XML / summary、PNG、完全traceと結果、修正前XMLを保存。raw Editor logはGit外の一時領域 `/private/tmp/rogue-g1-evidence/fresh/`。runner recordは `/private/tmp/rogue-g1-jobs/fresh1/completion.json`。Mac buildはUnityが生成するshader prefilter/runtime settingsとStandalone window設定だけを書き換えたため、build完了後に4つのtask-owned生成差分を検証済みsourceへ戻した。preview binaryはbuild時のwindowed設定を持つ。Unity source treeのevidence追加前後の同一性をGit diffで確認。

再実行（Editor引数）:

```text
-batchmode -quit -projectPath <worktree>/unity -executeMethod RogueTactics.Editor.G1Setup.Configure -logFile <configure.log>
-batchmode -quit -projectPath <worktree>/unity -logFile <import.log>
-batchmode -projectPath <worktree>/unity -runTests -testPlatform EditMode -testResults <edit.xml> -logFile <edit.log>
-batchmode -projectPath <worktree>/unity -runTests -testPlatform PlayMode -testResults <play.xml> -logFile <play.log>
-batchmode -quit -projectPath <worktree>/unity -executeMethod RogueTactics.Editor.G1Setup.BuildMac -logFile <build.log>
```

通常再検証はscene再生成不要。batchmodeでもgraphics有効。PlayMode testは操作中390×844 RenderTextureを維持して実描画し、raycastとpointer handlerでstart/next/play/pause/reset/setup/rules/trialsを操作する。

### Counterfactual results / input and provenance

各trialを `new Replay(Fixture.Baseline(), preference)` から開始し、terminalまで `Advance()` を14回。command sequenceはprotect=`0`を14個、attack=`1`を14個。予想はCore入力・結果に影響せず、Presentationのtrial記録にだけ保持する。

| 条件（B選好のみ変更） | 結末 | actions | 味方HP A/B/C/D | 生存 | heal残数 | SHA-256 |
| --- | --- | --- | --- | --- | --- | --- |
| ProtectAnchor | Victory | 14 | 16 / 16 / 12 / 10 | 4 | 0 | `e6f35225a2e812bc9e1e12521abb2ae94546650fceb8b8e64e2bf3950718b15d` |
| DirectAttack | Victory | 14 | 0 / 16 / 12 / 10 | 3 | 1 | `85770bb4c9e2c4cd5247a515e15bbdb3995dd6d20d4f44917fae832c109c9c2e` |

双方のHP/生存/資源を独立指標として表示。単一scoreや推奨は作らない。実action差は最初のBのProtect対Moveから生じ、次のXの被弾はguard条件で3、direct条件で6。counterは生存Aだけ。完全なevent orderとterminal stateは`protect.trace` / `attack.trace`に残る。今回のfixtureで技術的な対照差は成立したが、普遍的な戦術価値や面白さ成立は未証明。

### Adversarial review / deferred work

読み取り専用の独立レビュー＋root自己レビューで、Core/Presentation境界、single preference fork、合法性と致死順、キャラ役混同、未決UX固定、main/既存PR保護を確認。予想喪失・空白capture・label重なりを修正し、回帰検査を追加。human playは未実施。G1 TECHはこの固定実験の範囲、G1 HUMANとG2は未完了。

### Native previewの実操作観測

source `2d200ffb7769b1a286f7d0f3b8f60a4c0ecd2ee6`からbuildした `/private/tmp/rogue-gameplay-g1/build/G1Battle.app` を起動。Computer Useの実クリック（200ms press）と実keyboard入力で、Attack選択 → 自由予想 `I will compare remaining HP.` → Start → Next actionで被弾6/counter2 → Play to end → Victory/A0/3人生存/回復残1を観測。Baseline → Protect選択 → 自由予想 `I will observe protection.` → Start/Nextでguard軽減後の被弾3/counter2 → Play to end → Victory/A16/4人生存/回復残0を観測。Rules/Trialsで両予想と結果・trace hashが保持されることを実画面で確認し、最後にBaselineへ戻した。画面のgame領域は390×844（window chromeを含むcaptureは390×900）。これはagentによるnative Unity player操作であり、Human試遊や実機touchではない。

native操作の前に、短すぎる自動クリックがframe pollingに届かなかった。press時間を200msにして実入力到達を確認した。通常のpointer経路はraycast PlayMode testでも確認済み。入力や戦闘のルールを変更した結果ではない。

## Mobile Visual G1 / Issue #16 — build 2

専用branch `codex/mobile-visual-g1`、worktree `/private/tmp/rogue-mobile-visual-g1`。最新origin/main取得時のaccepted mainは`ab9fa5dc729dcea07f8680e7b22544627c5e5bed`。未mergeのPR #15 HEAD `aa1fc05b154abcfa0e1a5c90574bf91adc97d881`を明示的baselineにして、[Draft PR #17](https://github.com/tomooch/rogue-tactics-lab/pull/17)をそのbranchへstack。既存PRのbranch、main、Issue #13のanimationは変更しない。

検証済みUnity source **`32cba28058ae8069f065e0ac018a0572a4d91930`**。Core tree `50274c84cb56344d1394b4283833728c72cd7577`はPR #15 baselineと同一。初期状態、行動順、数値、event列、上記2つの完全trace hashは維持する。Aシロ/Bモモ/Cガル/Dミャルは今回の静止skin対応で、fixtureの能力を正式キャラ能力へ採用しない。resolution chunk / intent horizonは未決。

### Fresh run / I0

環境はUnity **6000.3.25f1 (e1dba0a9aba4)** / URP、iOS Build Support、Xcode **27.0 (27A266a)** / iphoneos27.0、Apple Silicon。新Editor processを順次起動し、全command exit0を確認。

| 対象 | 結果 |
| --- | --- |
| import / compile | PASS |
| EditMode | **14/14 PASS**（deterministic Coreを含む） |
| PlayMode | **6/6 PASS** |
| Unity iOS IL2CPP export | PASS。実exportの1024×1024 Marketing icon存在も検査 |
| game署名設定 | mainとUnityFrameworkがgame専用identity、profileはmainだけ |
| Xcode Release / generic iOS archive | exit0 |
| archive codesign / profile | deep/strict PASS、explicit game ID、新証明書1件、get-task-allow false |
| Unity Simulator export / Xcode ARM64 Simulator build | 両方exit0 |
| Internal-only upload | **exit0 / Upload succeeded**。ASC処理完了・本人提供は別gate |

PlayModeは390×844実描画、ノッチ/狭い左右safe area、48px操作面、HP文字の幅と非重複、詳細/比較本文coverage、各条件の予想保持、pause不変、各stepのevent投影とCore state一致、frozen hashを確認。callbackテストだけでなく、実InputSystemUIInputModuleへMouse/Touch stateをqueueする経路も確認する。batch EditorだけIgnoreFocus / AllDeviceInputAlwaysGoesToGameViewを設定しfinallyで復元し、product設定は変えない。keyboard高さ300/420pxで予想欄が上に出て、閉じると元位置へ戻り、Coreを変えない回帰検査を含む。

public XML/summaryは[evidence/mobile-g1](evidence/mobile-g1/)の`32cba28-*`。rawログは一時領域 `/private/tmp/rogue-mobile-evidence/build2-final/`、`upload2/`。runnerは`/private/tmp/rogue-mobile-jobs/build2-final/completion.json`と`upload2/completion.json`。buildによるURP prefilter/runtime settings・iOS backend/batchingの4つの生成差分だけを完了後にsourceへ戻し、検証後Unity treeを変更しない。

再実行のEditor引数（全てexact Editor、graphics有効）:

```text
-batchmode -quit -projectPath <worktree>/unity -logFile <import.log>
-batchmode -projectPath <worktree>/unity -runTests -testPlatform EditMode -testResults <edit.xml> -logFile <edit.log>
-batchmode -projectPath <worktree>/unity -runTests -testPlatform PlayMode -testResults <play.xml> -logFile <play.log>
-batchmode -quit -projectPath <worktree>/unity -buildTarget iOS -executeMethod RogueTactics.Editor.MobileG1Setup.ExportIos -logFile <ios-export.log>
-batchmode -quit -projectPath <worktree>/unity -buildTarget iOS -executeMethod RogueTactics.Editor.MobileG1Setup.ExportIosSimulator -logFile <sim-export.log>
```

device export時だけowner-local環境変数`ROGUE_IOS_SIGNING_SHA`と`ROGUE_IOS_PROFILE`でgame専用署名を指定。Xcodeは`-scheme Unity-iPhone -configuration Release -sdk iphoneos -destination generic/platform=iOS archive`。uploadは`xcodebuild -exportArchive`、manual signing、`method=app-store-connect`、`destination=upload`、`manageAppVersionAndBuildNumber=false`、**`testFlightInternalTestingOnly=true`**。署名鍵/profile/IPA/raw credential logsはpublic Git外。

### Actual Simulator interaction / V0・V1技術観測

source32cba28、version **0.1.0 / build 2**、Bundle ID `com.tomooch.roguetacticslab`。専用iPhone17 / iOS27.0 Simulator **Rogue Tactics G1 QA**へXcodeBuildMCPでinstall/launch。semantic snapshotはremote automation timeoutのため、Device HubのCUA native pointerと日本語software keyboardで実操作した。

1. 日本語「かつ」を入力中、keyboard上の入力面で文字が見えること、確定後に元の予想欄へ戻ることを実画面で確認。
2. Protect開始→次行動で守護3 / Damage3 / Counter2→連続再生→Victory14 / A16 / 生存4 / 回復残0。
3. 戻すで全初期HP/位置へ復元→Attackに変更→BがMove→連続再生→Victory14 / A0 / 生存3 / 回復残1。
4. 比較画面で両結果・hash prefix・Protectの予想を保持。完全hashは同source PlayModeでも一致。

private動画 `/private/tmp/rogue-mobile-evidence/build2-keyboard.mp4`、比較画像`build2-comparison.jpg`、keyboard開閉画像`build2-keyboard-{visible,restored}.png`はowner-local一時領域。publicには観測JSONだけを保存。独立reviewは最新keyboard開閉2画像でBLOCKER/MAJORなし。先行source7d3ec53の4実画像reviewもBLOCKER/MAJORなし、中央label/線の密度はMINOR。これはagentによるSimulator操作であり、実iPhoneやHuman試遊ではない。

### 修正と再検証の記録

- 初期実描画でHP重なり、詳細Mask alpha0による本文消失を検出。safe幅/label配置、Mask alpha1＋showMaskGraphic false、本文coverage検査を追加して再検証。
- event順序から早くpawnを消す箇所と移動後のguard線を修正。Death event時にだけ消し、Coreと表示の一致を検査。
- callback直呼びだけではnative入力の証明にならなかった。Mouse/Touch queue回帰を追加。device1/device3はbatch Editorの非focus routingで失敗し、test-only routing修正後device4はPlay5/5 PASS。
- source cdecba9の署名archiveはSDK別`iPhone Developer`優先によりexit65。game専用identityを`CODE_SIGN_IDENTITY[sdk=iphoneos*]`にも設定し、7d3ec53で署名archive/export成功。既存certificateを変更しない。
- build1のInternal uploadは必須1024px app icon不足でexit70。opaque RGB24のテスト用盤面emblemをUnityで生成し、全iOS icon slotsを設定。正式原画やbrandingの採用ではない。build2の実export gateとApple upload成功で修正を確認。
- Simulator実操作でkeyboardが予想欄を隠すことを発見。表示位置を補正し、型名とRect helperの衝突CS0119も明示型で修正。prepare2 Edit14/Play6の後、固定source32cba28で全fresh runと実keyboard操作を再実施。

修正前XML、旧sourceのsummaryも同evidence directoryに対象revisionを付けて保持する。旧PASSを最新sourceの証明として使わない。Mac previewのMobile sceneクリックは未確認だったため、現在の操作成功は上記Simulator実測だけに基づく。

### Distribution / 残るgate

Human承認の範囲でgame専用Bundle ID、Distribution certificate、explicit App Store profile、ASC **Rogue Tactics Lab / Apple ID6822532815**を作成。ASC「アクセス制限なし」は自動reviewで拒否後、2026-10-14の明示Human承認を受けて設定。内部グループ **本人限定 G1**は自動配信OFF、本人Account Holder1名のみ、作成時はビルド0件を確認。新game資産だけを用い、SizeSnapと既存credential資産を変更しない。

**I0 PASS / I1のASC配布設定PASS**。2026-10-14、Human再ログイン後にbuild2（0.1.0/2）の処理完了を確認。実装はローカルreplayのSHA-256照合のみで通信/暗号化機能を追加しておらず、Appleの[暗号化回答手順](https://developer.apple.com/help/app-store-connect/manage-app-information/overview-of-export-compliance/)と実sourceを確認して「上記のアルゴリズムのどれでもない」を保存。buildは「テスト準備完了」になり、「本人限定 G1」へ追加後「テスト中」、build詳細の内部グループ1件/テスター1名を確認。グループ画面でも内部テスター1名・ビルド1件、本人「招待済み（2026年10月14日）」とbuild0.1.0(2)「テスト中」を確認。日本語の操作説明も保存。owner-local証拠`/private/tmp/rogue-mobile-evidence/asc-build2-testing.jpg`と`asc-build2-self-invited.jpg`（一時領域）。本人の端末での招待受領・install/起動成功は別の実測として未確認。I2はphysical iPhoneのtunnel unavailableのため起動/touch/IME未検証、HUMAN見た目・理解・面白さ・次の自発的変更は未評価。private原画を持たないpublic checkoutのV0は未設定。一般公開、外部tester、公開リンク、App Store審査/リリース、main merge、Draft-to-Readyなし。CI workflow/checksは未設定でCI PASSを主張しない。

#### 招待到達の再確認

2026-10-14、Humanから「TestFlightに来ていない、SizeSnapしかない」と報告。ASCの本人1名/ビルド1件と「招待済み」を再確認し、同じ本人だけを選択して再招待→再送信、処理dialog終了を観測。受信箱への配達・招待承諾・端末表示は未確認。したがってI1のASC設定PASSとend-to-end到達は分け、後者は未達のまま。新規招待はメールからTestFlightで承諾する[Apple公式手順](https://developer.apple.com/help/app-store-connect/test-a-beta-version/add-internal-testers/)をhandoffへ明示し、端末表示確認前にインストール可能と断定しない。SizeSnapや別アカウント/外部testerは変更しない。再送後のowner-local画像は`/private/tmp/rogue-mobile-evidence/asc-build2-reinvited.jpg`（一時領域）。

### Human試遊feedbackと視認性修正（2026-10-14、build3技術検証済み）

Humanは招待メールを確認しiPhoneで開くと回答、その後「できた」と報告。さらに実際の見た目として、キャラが見づらい・キャラからの線が見づらい・斜め視点が見づらい・詰まって見える・キャラが大きすぎるかもしれない・アニメーションなしでは面白くなさそう、と報告。追加で「頭にバーを被せることが認識阻害。下もしくは分離」と指摘。V0/HUMANの視認性・期待感は未合格。端末model/iOS/実機capture/全操作QAは未取得であり、招待成功や感想から未観測の全I1をPASSにしない。

旧build2のUnity実画像と独立reviewで、orthographic cameraのyawと浅い俯角による駒群の重なり、spriteに対するセル間隔不足、キャラ上を横切る細い線、頭上HPの問題を確認。Core座標・trace・初期条件を変えず、Presentationだけのセル倍率/俯角/余白、足元HP、縁取り方向矢印を修正中。頭上HPは採用せず、各シルエットの下かつ隣キャラとも重ならないことを回帰検査する。animationへの反応はレイアウトで解決したと扱わず、別Issue #13の未完課題として保持し、今回の静止キャラ契約を黙って拡大しない。

job readability1でcompile/PlayMode/390×844実描画を再検証。修正後のHuman GOはまだない。旧画像はowner-local `/private/tmp/rogue-mobile-evidence/readability/build2-before-*.png`（一時領域）、private原画入り画像はpublic Git/Notionへ含めない。

readability1はcompile PASS、PlayMode5/6。追加回帰が「HP X must not cover A」を検出。新画角でも中心pivotの球敵の前縁がcellより下へ伸び、足元HPが次行の味方へ入っていた。敵の表示本体/眼/影だけをcontact edgeがcellに揃うよう補正し、Core root位置やstateは維持。readability2で再描画・再検証中。失敗XMLは`evidence/mobile-g1/readability1-failed-play.xml`。

readability2もcompile PASS、Play5/6。初期/守護/被弾の実画像で足元HP・人物非重複は確認したが、新矢印が描かれていないため未合格。testの事前LogAssert.Expectが後続assertの原因を「terminal log不在」で覆ったため、terminal/hash/event比較のassertは維持し不要な事前log期待だけ除去し、actual Canvas mesh/色/cull/pathを診断するreadability3を開始。画面は今回のowner-local private実Unity renderで、Humanの修正後GOではない。

readability3の診断追加でUnity6のCanvasRenderer.GetMesh APIを旧1引数形式と誤記しcompile FAIL。実EditorのUIModule XMLを確認した0引数GetMeshへ修正し、readability4で診断を再実行。製品のCore/数値には変更なし。

readability4はcompile PASS、Play5/6。actual Canvas mesh取得でMissingComponentExceptionとなり、新custom MaskableGraphicにCanvasRendererが無いことを特定。経路値があっても描画不能だった。RequireComponent(CanvasRenderer)を追加し、readability5でactual mesh頂点/cullに加えて画面上の経路から色付きpixelをsampleする回帰を追加。HP/人物の非重複と両trace gateは維持。

readability5はcompile PASS、Play5/6。矢印actual mesh/cull/pixel検査と実画像確認は成功。戦闘途中の「Core intention avoids B」で、Move後もpreview用の古い矢印が残り、移動先Bに被ることを検出。Core Move/Death eventでaction arrow/ghostを消す表示修正を追加し、readability6で全frameの人物回避＋足元HP回避を再検証。Coreのevent生成や時刻は変えない。

readability6はcompile PASS、全戦闘frameのsilhouette/足元HP/矢印回避、両terminal/hash/event比較まで通過。最後のNoUnexpectedReceivedが、診断時に期待登録を外した正常MOBILE_G1_RESULTログを未処理として検出しsuiteは5/6。元のLogAssert.Expectを復元しbuild3設定とともにreadability7でEdit14/Play6を再実行。独立reviewは最新初期/守護画像の範囲でBLOCKER/MAJORなし。MINORは矢印終点/上部event receiptの標的との距離、画角変更で盤面が平面grid寄りに見える点。Humanの再評価は必要で、animation不足は未解決。

readability7はUnity6000.3.25f1でConfigure/import PASS、EditMode14/14、PlayMode6/6 PASS。全戦闘frameの人物間/足元HP/矢印非交差、actual arrow mesh/色pixel、両trace hashとCore event投影、狭いsafe幅、keyboard/Mouse/Touchを確認。実画像で頭上HP被りを解消。Editor再生成はsceneのobject IDだけ変えていたためsceneを元へ戻し、auto生成のiOS rendering flagだけも復元。buildNumber3はEditorが生成した差分を保持。sourceを固定してfresh import/tests・署名archive/Simulator再buildへ進む。

ASCをfresh reloadし、本人の状態が**インストール済み0.1.0(2)**、device列が**iPhone17 / iOS27.0**になったことを観測。招待メール到達はHuman回答、承諾/インストールはASC実測とHuman「できた」報告、起動後の見た目はHuman feedbackとして記録する。専用Simulatorとは別のASC TestFlight実機配布証拠であり、全touch/IME/safe areaの独立QAや修正build3成功へ転用しない。private screenshot `/private/tmp/rogue-mobile-evidence/asc-build2-installed.jpg`（一時領域、public Git外）。

固定source d19a135のbuild3-finalは全工程完了：fresh import、Edit14/14、Play6/6、iOS export、署名archive、Simulator export/build PASS。upload3もgame専用codesign/profile/Internal-only検査後exit0。両runner completion/artifactを読んで確認済み。build時に生成されたrendering/cacheの4設定差分だけを復元し、Unity sourceはd19a135と同一。

専用SimulatorのCFBundleVersion3を確認してinstall/launch後、CUA native pointerでProtectの開始→次行動（Guard3/Damage3/Counter2）→連続再生（Victory14、A16/B16/C12/D10、生存4、回復残0）→戻す→Attack開始（B Move）→連続再生（Victory14、A0/B16/C12/D10、生存3、回復残1）→両結果/hash比較まで実画面で観測。頭にHPを重ねず足元へ置き、方向矢印が人物を迂回して描画されることを確認。build3 native試行の予想は空欄、日本語native keyboardの実操作はbuild2で観測した範囲。最新public観測JSONは`evidence/mobile-g1/d19a135-native-observation.json`。owner-local動画`/private/tmp/rogue-mobile-evidence/build3-readability.mp4`、画像`build3-native-guard.png`/`build3-comparison.jpg`（一時領域）を保存。build3のHuman/実機評価とアニメーション不足は未解決。

2026-10-14、Apple処理後のbuild0.1.0(3)にbuild2と同じ暗号化回答を保存して「テスト準備完了」を確認。本人限定G1へ追加し「テスト中」、build詳細の内部グループ1件/テスター1名、日本語の変更点と操作説明の保存・reload後保持を確認。iOS一覧でもbuild3「テスト中」/本人限定G1を実画面で再確認。既存build2を期限切れにせず、外部グループ/公開リンクを追加しない。private証拠は`/private/tmp/rogue-mobile-evidence/asc-build3-testing.jpg`と`asc-build3-self-notes.jpg`（一時領域）。public記録は`evidence/mobile-g1/d19a135-asc-distribution.json`。build3の本人端末install/起動・Human再評価は未確認。Notion Todo/Tried & Learned同期成功。

## HQ-REF-1 実行中 — Issue #20

基点PR #17 `ce4ffac8d2216973c391d801cf5f6d41fbde66b5`の独立control worktreeでUnity6000.3.25f1のMobileG1入力回帰4/4と390×844実captureを再取得。R1候補はEdit14/14、通常player flow/両frozen hash/全event投影/途中pauseのcursor固定/Mouse/Touch等6/7を確認し、残ったdeveloper Resetラベルの折返しを修正後、その戦闘・safe-area回帰1/1 PASS。これは最終統合sourceの全回帰を代替しない。

R2初回の実Unity画像で75°/63°を固定yawで比較。Core状態不変、camera/product tests2/2 PASS。しかし規則的な舗装が広すぎ、原画の浮遊遺跡・花・滝・立体感が読めずV0 FAIL。独立画像reviewも同じ主因と小さなcast/portraitを指摘。テスト成功をHQ成功とは扱わず、camera framing、実3D奥行き、舗装形状、foot HPとcast scaleを修正中。63°の奥行きの差を観測したがHuman preferenceは未取得。

Private実画像はcontrolの `unity/Logs/mobile-g1/private/`、R1記録 `/private/tmp/rogue-hq-evidence/r1-captures/`、R2初回 `/private/tmp/rogue-hq-evidence/r2-initial/`（owner-local一時領域）。公開Gitへ画像を入れない。最終source-linkedの画像hash・XML・段階別ledgerは完了後追記する。現在のTestFlightは既存build3までをfresh ASCで確認。HQ新buildの配布・実機評価は未実施。

R3の途中停止regressionは実際に駒が移動し始めてからpauseを押し、押下瞬間・停止中のpose/cursor不変と再開時Moveが1件だけになることを確認。source修正後のPlay9件中8件が通過し、残ったfield内HP B/D重複は自動checkが検出した。labelをownerの下へ保ちつつ近傍で横避けする処理に変更して再描画中。HP/生存/2本のtraceは変更しない。

フレーム間隔のowner-local計測は取得可能。先行R3のEditor/Metal・captureを含むsample1329でp50 16.692ms/p95 16.740ms等を記録。ただし最終sourceの値ではなく、Simulator・iPhone実機値でもない。物理device探索は0件で、実機QAは未実行。値をiPhoneの30fps/thermal/memory PASSへ読み替えない。

### HQ candidate の品質判定と残るgate

接地影/SSAO/skyと浮島構図のpivot後も、actual 390×844 renderは舗装の反復、植生・石材の簡素さ、滝/島側面の弱さ、2D人物と3D照明の差が残る。**V0 FAIL、R2品質BLOCKED**。同型の色/カメラ微調整を続けず、ローカルの造形asset passが必要と判断。実行可能な比較候補は保持するが、HQ完了やHuman GOとは報告しない。足元HPの非重複回避はX/Bなどを横へ離す場合があり、所有者との関係の読みやすさも残課題。

User指定パスの941×1672画像は実測SHA `99a76f33c60e74d7fd890e9cf188531280e030e58a5893bafd90899ea2b965b8`。Issue PRIMARY `9b4ee65b5fe3dfeaa0938cb09aa928eb67bf99cfcb06b9ea1423208fe6aa6621`とは異なる。同一bytesと主張せず、supplied local reference比較とPRIMARY照合未完を区別する。

R0はasset/provenance/control監査済みだがPRIMARY照合未完でPARTIAL。R1/R3の最終統合判定は固定sourceの全回帰結果へ紐付ける。R4はnative build/Simulator/ASCと実機を分けて記録する。R5はPENDING HUMAN、G2はNOT STARTED。真のsprite gaitは#13のまま。Notion正本の取得/更新能力がこのexecutorで得られず、今回の同期は未実施。Issue/PRの実行記録をNotion正本に昇格させない。

最終統合candidate-finalはConfigure PASS、Edit14/14、Play8/9。守護hop後に最終poseへ戻した際、guard lineが旧投影のままでB輪郭へかかる失敗を検出。RefreshActors後にも守護線を再投影する修正を追加し、全Play9件で再検証する。失敗をテスト除去や回避assertで処理しない。

修正後yaw-finalはConfigure/import PASS、Edit14/14、Play9/9 PASS。guard lineの最終投影と障害物迂回、yaw0°での全戦闘frame輪郭/HP/線回避、両hash/event投影、移動途中pause保持を確認。これをcommitで固定し、fresh runとnative再buildへ進む。品質V0 FAILとHuman未評価は維持。

固定source c51aab1のnative4はfresh import、Edit14/14、Play9/9、iOS export/署名archive、Simulator export/buildすべてPASS。build0.1.0(4)の実install/launchを確認。しかしnative日本語keyboardを開くと予想欄が隠れ、on-screen kana入力は閉じた後だけ確認できた。旧mock-areaテストだけでは検出できなかった不具合。uploadを保留し、入力focus中はtitle直下へdockする修正をd782437にcommit、通常/developer両layout・reported area0の回帰を追加。新sourceで全検証・archive/Simulatorを再実行中。c51aab1の成功を新sourceへ転用しない。

### HQ final native evidence — source d782437

Source `d7824378755d52cffbdb6add558bef0f50baefe8`。Unity6000.3.25f1 / Xcode27.0(27A266a) / SDK27。fresh import、Edit14/14、Play9/9、iOS export/ゲーム専用署名archive、Simulator export/build PASS。ビルド生成のcache/rendering差分のみ復元し、保持するUnity sourceは固定commitと同一。公開結果は `evidence/hq-ref/{native-build.json,edit.xml,play.xml}`。

専用iPhone17/iOS27 Simulatorへ0.1.0(4)をinstall/launchし、CUA native pointerで日本語kana「あ」の入力・確定・欄の復帰、Protect開始→途中pause→表示保持→再開→勝利14行動、生存4/HP A16 B16 C12 D10/回復残0、reset→Attack開始→勝利14行動、生存3/HP A0 B16 C12 D10/回復残1、両結果と保存予想・hash比較を実画面で確認。実ログでも両full SHAが固定値と一致。`native-observation.json`は操作/結果/限界を記録。

Simulator native Metalのframe intervalはProtect sample1328 p50 16.666ms/p95 17.268ms、Attack sample1281 p50 16.666ms/p95 16.697ms。録画/host負荷を含む。実iPhoneのfps/thermal/memoryは未観測。Editorの最終source frame intervalは別JSONとして保持し、混同しない。

Private証拠（一時領域、public Git外）：`/private/tmp/rogue-hq-evidence/build4-final-native.mp4`、30秒抜粋`build4-action-clip.mp4`、`build4-paused.jpg`、`build4-comparison.jpg`。比較用`private-comparison.html`はHuman指定画像と実Unity guard画像を並べる。Unity 390×844イベント画像のSHA/所在は`capture-manifest.json`。原画/skin本体・動画・署名資産・rawログは公開Gitへ含めない。所有者はローカルファイルを直接開いて確認できる。

| Stage | 判定 | 範囲と未達 |
| --- | --- | --- |
| R0 | BLOCKED（監査は実施） | control/provenance/許可境界を確認。PRIMARY bytesは指定ローカル画像と不一致、Notion同期不可。 |
| R1 | PASS（技術検証範囲） | 通常導線、actor order、safe area/44pt、入力/停止/比較を自動/nativeで確認。Human UX評価は未実施。 |
| R2 | BLOCKED / V0 FAIL | 実3D環境を実装・複数比較/修正したが原画の造形・密度・浮島感へ未達。ローカル造形asset passが必要。 |
| R3 | FAIL（視認品質） | event順/HP/死亡/両hashとmotion/pause整合はPASS。長い迂回矢印が移動経路に見えやすく、actor/targetの即読性は未達。true gait #13は別。 |
| R4 | BLOCKED（実機） | archive/Simulator/IME/両戦闘はPASS。本人限定build4 upload実行中。I2実iPhone・thermal/memoryはPENDING HUMAN。 |
| R5 | BLOCKED / PENDING HUMAN | HUMAN_VISUAL_GOとHUMAN_FUN_HYPOTHESISは未評価。 |
| G2 | NOT STARTED | HQ gateの先に進めていない。 |

仮説H-HQ1の期待は魅力・因果理解・視聴継続意欲。観測は上記agent実操作と独立reviewに限定され、Humanの理解/面白さを証明しない。判断：比較可能な実行候補をDraft PR #21として保存し、V0 FAILを保持。同型の平面scene微調整は止める。次の有効な変更はローカル造形assetと長い意図線の視認性を対象にした別の可逆pass。既存Core・原画RGB・承認境界は維持する。

2026-10-15 16:05 JST、source d782437の0.1.0(4)はゲーム専用archive/codesign/profile/internal-only検査後にupload exit0。ASCをfresh表示し、同gameのbuild4「処理中」を観測。旧build3/2の本人限定G1配布を維持。新build4のグループ追加/本人の端末installは、この時点では未確認。public `internal-upload.json` とprivate `/private/tmp/rogue-hq-evidence/asc-build4-processing.png` を保持。

最終独立reviewはd782437のGuard/Counter/Heal/Death実画像とnative停止/比較画像を確認。長い折れ線による非移動effectの誤読、上部表示の小ささ/低コントラスト、足元ラベルの密度、比較modal下部にportraitが重なる階層競合を残課題として認定。比較文・両結果は読め、event/hash/HPの新たなデータ不整合は観測なし。これらを品質PASSに読み替えず、現candidateをDraftに保持。

### build4 本人限定TestFlight配布の実測

2026-10-15、Apple処理後の0.1.0(4)へ、以前の同gameと同じ暗号化区分（上記アルゴリズムのどれでもない）を保存。今回はPresentation追加のみで通信/暗号化実装・依存を追加していない。ASCの「テスト準備完了」を確認後、既存「本人限定 G1」だけへ追加して「テスト中」を観測。build詳細はグループ1件・内部テスター1名。source d782437/PR21、通常操作、原画との差・長い線・比較画面の重なり・実機未検証を明記した日本語テスト説明を保存し、reload後の保持を確認。新app/外部tester/公開リンクなし、旧build2/3を期限切れにしていない。

**R4のarchive/Simulator/ASC本人限定配布はPASS、I2実機はPENDING HUMAN**。本人端末でのbuild4 install/起動・実機性能・見た目/面白さは未確認。R2 V0 FAIL・R3視認品質FAIL・R5未評価を配布成功で上書きしない。private証拠 `/private/tmp/rogue-hq-evidence/asc-build4-self-notes.png` と `asc-build4-testing.png`（owner-local一時領域）。Notion同期は未実施。CI checksなし。PR21はDraftのまま、main/#15/#17 HEADを維持。

## HQ Pass2 開始 — packet 6192468412

PR21の既存HEAD72552b6・同branchで再開。Pass Aはruntime反復舗装生成を廃止し、オフラインauthor scriptと10 layer別OBJ（不規則な破断石面、周縁層、前面滝、遠景等）をimportする方式へ変更中。中央のCore floorは描画meshを持たないため、actor下の非障害物surfaceもassetで用意する。初回はbuild4と同じ55°/yaw0°・Core位置・HUDで比較。OBJの生成成功を美術品質の成功とは扱わない。

Build4録画をffprobeで再確認したところ、設定値30fpsに対して実ファイルは1052 frames/156.743s、平均約6.71fpsだった。前回のSimulator frame interval計測とは異なる値であり、録画の設定値を実capture cadenceと誤解しない。新passの10–20秒active clipはvendor simctl recordVideoで取得し、実frame数/時間/平均cadenceも記録する。

Pass B初回はConfigure PASS、Edit14/14・Play9/9 PASS。既存の全戦闘frame/HP/route/pause/hash/event投影gateを維持し、非Move時のpath不在、実局所Graphic mesh、比較シートがrosterより前に描かれる回帰を追加した。実画像と独立reviewで守護/反撃/回復/死亡の名前receipt・HP結果は整合。旧floating labelを名前にした副作用で巨大文字がfield左上へ出ることを発見し、EventMotion中は局所frame/HP/receiptへ整理。order header暗色背景、sheet不透明化とともに再検証する。

Pass2最終B: Configure PASS、EditMode14/14・PlayMode9/9 PASS（pass2-edit.xml / pass2-play.xml）。巨大floating非表示・暗色order header・不透明modalを再描画し、独立画像reviewでも旧指摘の解消と新規重大欠陥なしを確認。局所actor/target表示と名前receiptは実eventに整合。R2 V0 FAILは継続。capture SHAとowner-local一時パスはpass2-capture-manifest.json。build5向けsourceをこの記録とともにfreezeし、native検証は後続記録へ分離する。

Native build5 source f305135: fresh Edit14/14・Play9/9、署名archive・Simulator build/install/launch PASS。日本語kana入力確定、Protect pause/姿勢保持/resume/14行動/HP A16 B16 C12 D10/予想保存/full SHAを実測。ただしnativeでreset後にCompareが予想欄/開始へ重なる未検出regressionを発見。配布前に修正し、Compareを終了画面の結果導線へ限定、reset後非表示の回帰assertionを既存全trace testへ追加。f305135は最終配布sourceにしない。

Native vendor録画(f305135、再試行修正前): 19.483333秒/1169 frames、ffprobe実平均60fps。Pauseを含めず開始直後からの戦闘segmentを保存し、8秒/15秒の実frameも確認。旧7fps captureとの差を実測。これはSimulator録画cadenceであり実機fpsではない。最終修正sourceで再capture予定。private動画 `/private/tmp/rogue-hq-pass2/build5-protect-active.mp4`、公開metadata pass2-capture-cadence.json。

修正source d5e8e08の最初のnative再検証はpreflightで停止。前exportによるInternalIcon importer/URP生成設定/iOS PlayerSettings差分を検出したため、テストは未実行。直前のtask生成差分5件を監査してHEADへ復元後、別jobで再実行。旧Simulator bundleを誤って再installしたが、修正後native証拠には使わない。

### Pass2 最終source d5e8e08 — build5 local verification

Unity6000.3.25f1 / Xcode27.0(27A266a) / iOS SDK27。fresh import/compile PASS、Edit14/14・Play9/9 PASS、ゲーム専用手動署名archive/codesign設定・1024icon・Simulator build/install/launch PASS。公開証拠pass2-*.xml / pass2-native-build.jsonはこのsourceへ更新。exportが更新する5件のUnity生成設定は監査後にHEADへ戻し、Coreやpackage差分へ混ぜない。Unity生成asset/metaの空欄末尾spaceは実Editor由来として保持し、手書きsourceのdiff-checkはPASS。

専用iPhone17/iOS27 SimulatorでCUA実操作。Protect勝利14行動/4人生存/HP A16 B16 C12 D10/回復残0、reset後Attack勝利14行動/3人生存/HP A0 B16 C12 D10/回復残1、両full SHA固定一致。Protect後・Attack後ともresetで二択/予想欄/Startを確認し、Compareの遮蔽は解消。再試行後の日本語kana「あ」確定・通常位置復帰・比較への保存、不透明modal本文/操作の非遮蔽を実測。独立reviewの「DirectAttack-resetで入力が見えない」候補は、同じPNGのRoot再読で欄/Start描画を確認し、nativeでもAttack後resetを追加観察して再現しなかった。sheet外下端に終了画面のCompareが見える装飾上の残りはあるが、本文/操作を遮らない。

native frame intervalはProtect sample1329 p50 16.6666ms/p95 16.6919ms、Attack sample1281 p50 16.6667ms/p95 16.6838ms。host/録画負荷を含むSimulator観測で実iPhone性能ではない。CoreDeviceService初期化失敗により実機接続状態を今回は取得できず、実機/thermal/memoryは未検証。build5は未upload。ASC最新reloadは認証切れで、本人の再ログイン回答待ち。既存本人限定build4の状態を新build5成功へ転用しない。Notion未同期。

R0 PRIMARY/Notion BLOCKED、R1 technical PASS、R2 V0 FAIL/BLOCKED、R3 event/hash/局所表示/停止・比較の技術gate PASS（Human即読性評価は未実施）、R4 archive/Simulator PASS・新TestFlight認証待ち・I2未検証、R5 Human visual/fun PENDING、G2 NOT STARTED。高品質完成や原画一致を主張しない。

最終source最初のProtect録画は19.67秒/1182framesだが、5秒frameで既に終盤Death、16秒frameで終了画面。10–20秒active証拠として不採用。録画先行→native pointer Startへ手順を修正して再取得する。録画ファイル成立だけで契約達成としない。

Protect再取得の4–19秒を採用: 実14.9983秒/900frames（約60fps）。先頭Guardから後半C攻撃までactive、長いpause/終了画面を含まない15秒clipを確認。private `/private/tmp/rogue-hq-pass2/build5-protect-15s.mp4`。最終source d5e8e08の署名/profile/bundle/build/internal-onlyを再検査し、既存資格情報による本人限定uploadを開始。Appleブラウザ再ログインは回答待ちで、processing/グループ配布は未確認。

最終native動画確定: Protect14.9983秒/900frames、Attack12.9963秒/781frames（各約60fps、詳細ffprobeはpass2-capture-cadence.json）。Attackはsource6–19秒でX攻撃から後半A攻撃まで、setup/pause/終了画面を除外。実active segmentを各10–20秒確保。owner-local `build5-protect-15s.mp4` / `build5-attack-13s.mp4` をprivate比較HTMLへ追加。capture cadenceとframe interval/実機性能を混同しない。

### build5 upload result

2026-10-15 23:57 JST、final runtime source d5e8e08の0.1.0(5)を既存ゲーム専用profile/署名・internal-only・管理version変更なしで再検査し、upload exit0 / EXPORT SUCCEEDED。Apple transportは「Uploaded package is processing」を返した。ASC画面は同アプリへ再接続してもauthResult=FAILEDで、処理完了・暗号化区分・既存「本人限定 G1」1 testerへの追加は未確認・未変更。本人Chrome再ログイン待ちでここだけ停止。旧build2/3/4をexpireせず、public link・外部tester・別app・新credentialなし。公開証拠pass2-internal-upload.json。署名archive/原画/動画/rawログはprivateのまま。

今回の変更・修正・検証証拠は同PR21 branchへpushし、Draftを保持。R2 V0 FAILとPRIMARY fidelity未確認・Human visual/fun/実機未検証・Notion未同期を維持。CI checksなし。最終残作業はApple再ログイン後のbuild5処理/本人限定配布確認、および次の環境美術制作入力の具体化であり、高品質完成とは扱わない。

### 2026-10-16 PRIMARY RGB同一性の更新

Issue #20 [最新照合](https://github.com/tomooch/rogue-tactics-lab/issues/20#issuecomment-6203653575)により、PRIMARY 9b4ee65b… とMac指定PNG 99a76f33… はPNG bytesは異なるが941×1672の復号RGB全1,573,352画素が一致。LocalでもRGB SHA `fd52b3654adc91c3e086b21cc83a4d9cb1d2057a5cd527b0fbc5cbb3a15a3ce4` を再現した。以前のPRIMARY fidelity未照合という記載のうち、比較原画の同一性ブロッカーは解消。実描画の原画fidelity・R2 V0 FAIL・Human未評価・Notion未同期は別であり維持する。

### Pass3 representative corner closed loop (2026-10-16)

基準PR21 HEAD `cc3f81aa383d1bea931304b43fcbe22a7346ed4b`。private比較HTMLの実参照、26PNG、Protect15秒/Attack13秒のSHAとsourceを監査し、原画/build4/build5を同じ390px幅で直接比較。QuickTimeの通常再生と経過時刻/姿勢/HP/receiptの変化を観測。全frameを個別検査したとは主張しない。前縁の造形・材質・植物・滝を一角で試作→実Unity描画→独立敵対レビュー→同じ角の横帯/材質を修正→旧滝との重複除去。A/Bは各Configure PASS/filtered Play1/1 PASS（Edit0、全回帰とは別）。全回帰/最終実画像は後続の固定source証拠へ記録する。DoF Off単独診断は改善を示さずrevert。原画RGBは変更なし。

ASC認証は今回利用可能。build5内部は「コンプライアンスがありません」、グループ未設定と実画面で確認した。build4は本人限定 G1でテスト中。build5 upload成功と配布完了を区別する。今回は状態のreadのみでApple回答/グループ/資格情報は未変更。ローカル証拠・具体的比較は `evidence/hq-ref/pass3-review.md`。メディアはowner-local一時領域のみ。WebGPTからの直接参照可能な安全な共有経路は未確認であり、共有成功とは報告しない。

Pass3 final: Unity6000.3.25f1 Configure/import PASS、Edit14/14、Play9/9 PASS。既存の両固定hash、event/visible cursor、移動中pause、予想・結果比較・再試行、camera/足元HP/intent投影に加え、描画設定往復で遠景を含む元のshadow modeへ戻る回帰を確認。HQ world postprocess回避後のsetup/guard/heal実画像で人物の色・輪郭改善とcornerの層を確認。公開テストXML `pass3-editmode.xml` / `pass3-playmode.xml`、画像のSHAとowner-local所在 `pass3-capture-manifest.json`。Core tree `50274c84cb56344d1394b4283833728c72cd7577`・package・private4skin SHAは基準と一致。R2全体V0 FAIL、Human/I2/Notion未評価・未同期は維持。Simulatorはこの固定sourceで後続実行する。

Pass3 runtime commitは `9e5fd06eda2c1fe11cf883335c316b988a3f1845`。最終テストの全sourceファイルSHAとconfigured scene SHAがcommit内容と一致（`pass3-source-verification.json`）。公開メディアは追加せず、同branchへ通常push、Draft維持。[実行パケット](https://github.com/tomooch/rogue-tactics-lab/pull/21#issuecomment-6205066312)。

Notion接続が今回利用可能となり、既存[Todo](https://app.notion.com/p/3e3ad38889158105a09df12a35b633a7)と[Tried & Learned](https://app.notion.com/p/3e3ad388891581aba10ddf3e65a70047)へPass3実測・棄却したDoF仮説・局所改善/V0未達・ASC build5状態を同期しreadback確認した。以前のNotion未同期記録は当時の状態として保持。新しいHuman製品DecisionやHuman GOは作成していない。private画像/動画のNotionアップロードなし。

### Pass3 current-source Simulator result

runtime `9e5fd06eda2c1fe11cf883335c316b988a3f1845` のUnity export / Xcode Simulator build exit0、専用QA iOS27.0へinstall/launch PASS。実画面で新corner・人物/空の鮮明化を確認。ProtectはA13/X5/Y12の途中停止を保持→再開→14行動/生存4/HP16・16・12・10/回復残0。Attackは14行動/生存3/HP0・16・12・10/回復残1。比較modal/再試行/初期配置/IME確定文字の保存を実観測し、この起動sessionのnativeログで両full SHA一致。IMEテストでは入力操作から確定したliteral `aattackcheck` の保持のみを確認、指定英語の完全再現や日本語IME全ケース合格とは主張しない。

新DeviceHub録画はProtect55.333333秒/3322frames（意図的pauseを含む）、Attack30.956667秒/1873frames、1206×2622。Live観測とQuickTime通常再生で時間経過・姿勢/HP/receiptを確認。詳細・SHA・frame intervalsは `pass3-native-observation.json`。一時所在 `/private/tmp/rogue-hq-pass3/simulator/`。旧pass2動画とsourceを混同せず、今回のローカル開発binary番号5をAppleへupload済のd5e8e08/build5と区別する。新upload/配布は行っていない。ASTC decompression2件とURP depth fallback警告を記録、crash/exception/描画破損は観測せず。実iPhone性能・Human合格は未検証。export生成5設定は監査/差分保存後にruntime commitへ復元、Core/package/skin不変。追加commitは文書/検証メタデータのみ。

NotionはPass3の初回Todo/Learned同期とreadback済み。native最終結果はTodo更新のtool成功を確認したが、Tried & Learnedへの最終追記は自動承認レビューの利用上限により**未実行**（unsafe判定ではなくreview実行不可）。その追記は未同期として残す。許可回避・別経路での再送は行っていない。

## HQ-REF-1 Pass4 / fc005d4 (2026-10-17 Local Mac)

Unity6000.3.25f1 Configure PASS, EditMode14/14 and PlayMode9/9 PASS, actual390x844 product/camera captures. `evidence/hq-ref/pass4-source-verification.json` maps tested source-file/scene hashes to frozen runtime fc005d4; `pass4-editmode.xml`, `pass4-playmode.xml`, `pass4-capture-manifest.json`, `pass4-review.md`. Both G1 fixed hashes and all approved skin SHA preserved; Core tree unchanged. Keyboard return compares actual resting layout and verifies input/Start do not overlap; title/companion-name/HP vertical fit regression catches the observed rejected layout-A text loss.

Whole-screen comparison supports party/ground separation and stone-relief progress, not R2 V0/Human GO. Final26 PNG/contact/HTML remain private temporary local artifacts under `/private/tmp/rogue-hq-pass4/`; no cross-session media delivery. Current-source Simulator run pending. ASC refresh reached login; current compliance/group state unverified, no upload or new owner distribution. Apple old build5 is not fc005d4.

Pass4 native completion: frozenfc005d4 export/build/install/launch PASS, both14-action outcomes and full hashes match. Protect paused/held/resumed; both results/close/retry/initial state checked. Native on-screen Japanese composition「かつ」confirmed, input restored and exact value retained in result. Actual recordings82.22s Protect (pause/terminal included),47.90s Attack (terminal/comparison included),1206x2622; normal-speed Attack playback observed movement, local attack/HP11→5/receipt transition and terminal. Detailed limits/source/SHA in `evidence/hq-ref/pass4-native-observation.json`; this is Simulator evidence, not actual iPhone or TestFlight.5 export-generated settings diffs audited/restored, private patch retained. Current ASC login required; no new archive/upload/distribution.


## HQ-REF-1 Pass5 rejected art experiment / retained runtime fc005d4 (2026-10-17)

[WebGPT review5554614607](https://github.com/tomooch/rogue-tactics-lab/pull/21#pullrequestreview-5554614607) was executed from ca550012. CONTROL/A/B each ran actual Unity6000.3.25f1 Configure + filtered ProductFlow1/1, with seven fresh390×844 stages per variant. A improved water opacity but left disconnected shelves/tiny blooms. Repair B exposed the buried flower crown and improved grouped flowers/source connection, but its cliff reads as a uniform extruded wall. Root and bounded independent local image review rejected both whole vignettes; all19 candidate files restored, no art/code adopted or expanded. R2 V0 FAIL/Human pending remain.

Fresh retained-source full regression: Configure exit0, EditMode14/14, PlayMode9/9 PASS, both full frozen hashes and approved4skin SHA preserved. All tested C#/shader/OBJ/provenance bytes match retained HEAD; Core/tests unchanged. Generated Scene only differed in local object/fileIDs; normalized full serialized graph equivalence was asserted, tested raw Scene SHA retained in evidence, and task-generated ID churn restored. This is not a raw Scene byte-identity claim. `evidence/hq-ref/pass5-source-verification.json`, `pass5-editmode.xml`, `pass5-playmode.xml`, `pass5-experiment.json`, `pass5-review.md` record precise scope, source/hash, failure and production-capability gap.

Owner-local temporary `/private/tmp/rogue-hq-pass5/` holds21 CONTROL/A/B actualPNG, same-stage pairs/crops/contact/HTML, rejected-source patch and26 fresh retained images. No candidate motion/Simulator PASS; retained fc005d4 has previous Pass4 source-linked Simulator evidence. Historical Pass4 Attack video replay0.422→8.441→14.139s confirmed the opaque strip silhouette persists during movement; this is not new native execution. Current ASC DOM again shows sign-in: live build/compliance/group unverified, no new upload/archive/writes, real iPhone/Human pending. Public GitHub/Notion receive text/hash only; cross-session private-media sharing remains unestablished. Existing Notion Todo/Learned updated, no duplicate task/new product Decision. PR21 stays Draft.

## ART-CAPABILITY / retained fc005d4 (2026-10-17)

Existing offline tool/package/source audit found no installed DCC or Unity mesh-authoring package, but did find cached ShaderGraph17.3.0 rock FBX. Actual Unity6000.3.25f1 inspection exit0 (6 previews/9 LODs) preceded an editable source+four local edits+Mesh probe. A edit/save/reload/topology/bounds checks passed; actual390×844 A failed art. B repaired source-face visibility, editor preview and invalid-radius handling; data checks plus ProductFlow1/1 passed, but phone image and independent local reviewer still reject limestone form and floating ivy. A/B each filtered Edit0/Play1, not full regression. GUI drag/save/reopen/Undo unobserved. **BLOCKED_ART_CAPABILITY**; no new full-suite, native/device or Human PASS claimed.

Only tracked scene Mesh reference restored; all temporary probe entries removed after private source/meta preservation. Final Unity/tools, Core/tests, approved skins, package files and retained Scene equal baseline. Previous retained-source14/14・9/9 remains prior evidence. Public `evidence/hq-ref/art-capability-review.md`, JSON,2PlayMode XML and noncompiled probe-source text record actual conditions, failure, provenance/license and cost/privacy options. Private source/comparison artifacts remain `/private/tmp/rogue-art-capability/`; no external original/skin/media/model upload. PR21 Draft, no merge/Ready/distribution/installation/purchase.

## Local Blender / Astra closed loop — 2026-10-18

PR21開始HEAD `78bbaa7c44c9c7ceeedad22974205890bae130e2` / Draft、保持runtime `fc005d4ddee3edc5ac5b035ecfefb5e132f5e25a`。公式Blender5.2.2 LTS ARM64のSHA/署名/公証と実GUI edit→Undo/Redo→save→close/reopenを確認。原型は独自code下地＋実GUI編集で、純手彫り/品質PASSとはしない。CONTROLとA/B/Cは各390×844の7場面、filtered Edit0/Play1/1、両full frozen hash assertionsを確認。独立local pixel reviewも全3案を棄却、Astra4相談はsanitized text-onlyで画素未閲覧。**BLOCKED_ART_PRODUCTION / R2 V0 FAIL / 採用0**。source-free詳細・保存source/実画像SHA・コマンドは `evidence/hq-ref/longrun-review.md` / `longrun-evidence.json`。

A/B/CのOBJ/native Mesh/helperをprivate保存してtask-owned差分のみ撤去し、Scene/Unity/toolsは保持runtimeへ完全復元。保持sourceのfresh全EditMode14/14・PlayMode9/9 PASS（各exit0）、両full frozen hashを再assertし、Scene/承認4skin SHA一致・Unity/tools差分0とuntracked source0を確認。公開XMLは `longrun-editmode.xml` / `longrun-playmode.xml`。Simulator保持sourceの新export/build各exit0、5生成設定差分をprivate保存後に復元。専用QA iOS27.0にinstall/launchし、両14行動/full frozen hash・Protect停止保持/再開・比較/再試行・かなcomposition/確定「かつ」の結果保持を実観測。新184.635秒録画とQuickTime標準再生の有限Attack区間も観測。ASTC decompression2件とshadow depth fallbackあり、crash/exception観測なし。実iPhone fps・全動画毎frame視認とはしない。private PNG/HTML/GUIスクショ/`.blend`/meshはowner-local一時領域 `/private/tmp/rogue-hq-longrun/`、公開uploadなし。WebGPTのprivate画素への別session経路は未成立。Human/物理iPhone/新TestFlight/CIは未検証、旧Apple build5(d5e8e08)を今回sourceと混同しない。

## Integrated rim Gate0 / retained fc005d4 — 2026-10-19

開始HEAD7cb7f0c/Draft、保持runtimefc005d4。CONTROL/A/BをUnity6000.3.25f1で各7場面390×844に新規描画。各filtered ProductFlowはPlay1/1（Edit0選択）、両full fixed hash assertions/Scene/4skin SHA/固定source一致。Aは旧rim遮蔽、統合処理を修正したBも平棚/吊り板/歯状スロットと水・蔦の支持不足でrootと独立local画像reviewがFAIL。Astra native gpt-6-astra/high2相談はtext-onlyで画素未閲覧。Gate0未通過なので詳細sculpt/全域展開/採用0、BLOCKED_ART_PRODUCTION・R2 V0 FAIL。

失敗source/画像/helperをprivate保全し18tracked artファイルを復元、2一時helperを除去。復元後の新full Edit14/14・Play9/9各exit0（2026-10-19 12:35:59–12:38:41 UTC）、両full SHA一致、Scene/承認4skin SHA一致、Unity/tools byte差分0・untracked source0をassert。新7場面再取得しsetup復元を実閲覧。raw XML/source条件/hash/失敗runは`evidence/hq-ref/integrated-rim-{editmode.xml,playmode.xml,evidence.json,review.md}`に記録。初期Blender removed-object参照、sandbox Metal起動/通知DB拒否、検証準備のGit lock/harness未作成失敗も成功runと分離。

今回Simulator/ASC/TestFlight/物理iPhone/候補動画の新規検証はなし。前回保持sourceのSimulatorはhistorical longrun証拠、Apple旧build5(d5e8e08)は別source。private PNG28枚（CONTROL/A/B/復元後各7）、比較HTML/`.blend`/OBJ/native MeshはMac一時領域`/private/tmp/rogue-hq-rim-integrated/`。公開はtext/hash/XMLのみ、WebGPTの別sessionからのprivate画素共有は未成立。Humanの可愛い/見やすい/楽しい・物理iPhone・新build配布・CIは未合格/未実行のまま。

## Free CC0 source closed loop and approved-skin recovery — 2026-10-21

開始HEAD `a86b6c29ce09395391360f80eedd0200c45bfa34`、同PR21 Draft/base維持を再確認。消失した4skinを既存offline工程で全承認SHA一致に復旧し、実Editorが生成した4texture metadataとSceneの4GUIDだけを修復した。他のScene bytes一致をassert、raw Scene SHAは`01c8235530465fbeac2e6c999333fd9f8dcfe93f87e394ed91cfecdf55c8129f`へ変わり、旧raw SHA不変とはしない。private PNGを公開せず生成metadataのみ追跡する。

無料Coastal Cliff01のA/B/Cは各実Unity390×844の7場面・filtered ProductFlow Play1/1（Edit0）と両固定結果を検証。独立local reviewerはrootの採用意図/予想を受けずA/C計12画像を実閲覧。Cの局所量感/lipには小差があるが支持/窪み/植物接触と全体の美術向上は未達、採用0・R2 V0 FAIL。片面/両面の診断でカリング主因を棄却。初回診断はtemporary Debug.Log未処理で失敗し、限定修正後の診断Play1/1・3実PNGで切り分けた。失敗runを成功へ置き換えない。

不採用6artファイルを検査してHEADへ戻した後、新規全Edit14/14・Play9/9各exit0（2026-10-20 22:22:50–22:25:30 UTC）、両full fixed hash、Core/tests tree、承認4skin/凍結source/復旧Scene保持を確認し、復元7PNGを新取得。sourceは開始HEAD＋4参照修復、Unity diff SHA `4e1e2823ee5ac5050518a4dc71c9ff47ea0f267ec20c72d21490743020b7f014`。[source-free各test・run・SHA記録](evidence/hq-ref/free-source-evidence.json)、[実画像の観察/修正/棄却記録](evidence/hq-ref/artist-source-pilot.md)。raw XML/log/`.blend`/PNG/比較HTMLは既存ignoreのowner-local `_userwork/hq-evidence/2026-10-20-free-source/`へ保持。新Simulator/候補動画/TestFlight/実iPhone/Human fun/CI成功を主張しない。旧Apple5(d5e8e08)と混同しない。

## 2026-10-21 無料stylized native A〜Dと保持版の新全回帰

作者Quaterniusの公式CC0 nativeを実Blender5.2.2 LTSで検査。missing textureの依存取得は最初のLicense.txtがDrive quota exceededとなり失敗、必要4PNGは0。制限迂回せず既存paletteで構造のみ実験した。A〜D各7実PNG・filtered ProductFlow Play1/1/Edit0・両fixed結果。Cは各石のclosed/outward/切削前後の正体積と全cap boundsで欠損を修復、通常scene-focused .blend再openを確認。Dは既存leaf/花の根元と面姿勢だけ変更し、石/水等7OBJはCとSHA一致。中立reviewerは実PNG、D時は承認原画も見て、接合/植物根付き/水出口の弱さから材質仕上げへNO寄り。rootも全案棄却し18task-owned artファイルをSHA検査後にHEADへ復元した。

復元job `0761a270-4a6b-4ae6-8441-a6a00db45188` は193.34秒/exit0。実Unity6000.3.25f1、新全Edit14/14（01:35:23 UTC）・Play9/9（01:35:46〜01:38:14 UTC）、両full fixed hash、承認4skin、55凍結source、Core tree50274c84…/Tests tree1ecdc31d…、復旧Scene SHA01c82355…を維持。実行HEAD `f64e04c58b003ed5bc79cb7374b3d8f5caccaf97`、Unity diff SHA `e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855`（差分0）。新7PNGを取得しrootは復元setupを実閲覧した。

[source-free実行JSON](evidence/hq-ref/free-stylized-evidence.json)にA〜D/復元各source・test名/結果/XML SHA/PNG SHAを収録。raw証拠はowner-local `_userwork/hq-evidence/2026-10-21-free-stylized/`。原画/CONTROL/A〜D計16PNGをbytes不変で埋込んだprivate比較HTMLとmanifestも保持。browser file URLはpolicy拒否、迂回せずHTML表示検証は未実施、観測は直接PNG閲覧。外部sessionへの媒体共有は未成立。Astraはtext-only助言で画素未閲覧、新GUI編集・動画・Simulator・TestFlight・実iPhone・Human品質・CI成功は主張しない。R2全体V0 FAIL、採用0、旧Apple build5(d5e8e08)とは別。


## B quarter-view trials / retained Regular font — 2026-10-23 Local Mac

Start PR21 HEAD36d5a28, same Draft branch/base. A–D: filtered ProductFlow Play1/1, Edit0, each7 fresh390×844 images. E–H full suites each Edit14/14, Play8/9; unchanged silhouette/HP assertions reject overlap at initial state or step3/4. Root and independent actual-image review reject cast shrink/floor dominance; all four task-owned Presentation files restored to start HEAD. Candidate source patches/images/manifests remain owner-local. No camera candidate adopted.

Font-only retained execution: Unity6000.3.25f1 EditMode14/14, PlayMode9/9, both full fixed hashes/event order, pause/movement, safe areas, input/compare/retry, strict silhouettes/HP/Move-only routes pass. Source HEAD36d5a28 + Unity diff SHA256 `5a989b2a0745e0c25e90e83c97128ba922924ae8174c7dbfb8d035fec7a25e59`; Core tree/Scene/all4 approved PNG SHA preserved. Runtime change only existing OFL variable Noto default100 → static Regular400, output SHA256 `9235091dd518cd58e6d643f048fa3f3cabe9fdb6631dc9f1f82375c05b67f1e5`. Root viewed7 fresh frames, independent reviewer viewed setup/guard/counter/comparison: clearer glyphs/numbers, no new clipping or corruption. New header/order regression plus diagnostic coordinates do not weaken existing checks.

Evidence: [review](evidence/hq-ref/quarter-view-review.md), [source/result/capture hashes](evidence/hq-ref/quarter-view-evidence.json), `quarter-font-editmode.xml` / `quarter-font-playmode.xml`. Private `_userwork/hq-evidence/2026-10-23-b-quarter-view/` holds media and rejected-source patches. Fresh native font-only observation completed below; no new TestFlight or real-iPhone claim. Old build5 remains source d5e8e08…, not this source. R2 V0 FAIL; Human face-vs-full-rectangle criterion pending, no answer inferred.


Fresh font-only native source8c71051: Unity export exit0 (initial invariant guard correctly stopped on regenerated icon metadata); precise icon/URP/project export settings differences preserved privately and all5 restored. Successful export then Xcode build exit0, QA Simulator iOS27.0 install/launch and actual native Japanese setup/input/action/comparison observed. Both full native fixed hashes match. Protect pause/hold20.891s with visible UI ROI equality, resume/14action outcome, comparison/retry and initial state return verified. Japanese composing「か」→candidate「かつ」→keyboard dismiss/position return→result retention verified. Attack same initial fixture/preference change, movement/attack receipt and14action3survivor outcome/both comparison observed. Source/Scene/4skin/font frozen hashes remain unchanged; generated changes not committed.

[Native source/result/media hashes and limits](evidence/hq-ref/quarter-font-native-observation.json). Private Attack recording77.44s1206×2622/h264 with bounded normal QuickTime playback observations; not per-frame visual inspection, not physical-iPhone performance or Human fun evidence. Initial native AX timeout/invalid Simulator display name and delayed Finder observation are distinguished from game failures; actual QA interaction used existing Device Hub through CUA. R2 V0 FAIL/criterion question pending remain. No new TestFlight archive/upload/distribution.


## 2026-10-23 Reference-angle controlled retry

実行sourceはHEAD4d19223＋各frozen diff。Unity6000.3.25f1でangle-only/compact-depthは各filtered Edit0/Play1、compact-fit-fullは新全Edit14/14・Play8/9。両fixed結果/表示event/pause/prediction/comparison/retryのProductFlowは通り、既存Mobile readabilityがstep0 A/B全quad矩形接触で失敗。検査を緩めず棄却。3条件各7fresh390×844を保存し、root/中立local画像reviewはsetup/guard/counterの各3実画像を実閲覧。参考角度/二側面は改善したが、cast emphasis/HP ownership不足。新しい動画/Simulator/TestFlight/実iPhoneの検証なし。

4task-owned candidate filesをHEADへ完全復元し、Unity差分0確認。復元後に全suiteを再実行したとは書かない。復元runtime8c71051の既存14/9・Simulator証拠は新候補の成功証拠に転用しない。[source/result/failure/media SHA](evidence/hq-ref/reference-angle-evidence.json)、[実画面観察](evidence/hq-ref/quarter-view-review.md)。private原画/skin/PNG/動画は公開せず、owner-local `_userwork/hq-evidence/2026-10-23-reference-angle/`。R2 V0 FAIL・Human基準質問未回答・Draft維持。


## 2026-10-23 Integrated screen meaning / owner HP — Editor final candidate

Human指摘によりHPだけでなく画面構成と操作意味を修正。原画を実閲覧し、実Unity B→独立画像review→CのfullCanvas/方針時の同角度上方framing/compact結果→Keyboard手順修正→E全回帰を実行。B filtered Edit0/Play1、C/D全14/14・7/9、Keyboard targeted Edit0/Play1 PASS、E全**Edit14/14・Play8/9**。残る1testは既存全mesh矩形分離（最初のB/D接触step0）。検査を緩めず未解決とする。HP所属/表示済event比率/死亡/再試行、実EventSystemhitによるモモ→方針/任意予想→開始→停止再開→比較/再試行、条件別予想保持、両fixedhash/全表示event、queued mouse/touch、keyboard回避/復帰はPASS。

[統合UI観察と限界](evidence/hq-ref/integrated-ui-review.md)、[source/result/capture SHA](evidence/hq-ref/integrated-ui-evidence.json)、`integrated-ui-editmode.xml` / `integrated-ui-playmode.xml`。実行sourceは9ef6731＋凍結Unitydiffで、commitfilesをmanifest照合。rootは最終setup/policy/counter/比較を実閲覧、独立reviewerは原画/B/C実画像と限定sourceを検査。Core/Art差分0、承認4PNG/Regular400維持。private実画像/patch/logはowner-local `_userwork/hq-evidence/2026-10-23-integrated-hud/`、公開媒体なし。新Simulator source48cdc6cの結果は以下。過去8c71051の成功は転用しない。R2 V0 FAIL/Human/実iPhone未検証、Draftレビュー候補として保持し、旧黒札画面を新候補の拒否根拠にしない。


Fresh integrated-UI native runtime `48cdc6c90d8c42f536970d256d3a2a67f65a2178`: Unity6000.3.25f1 export/Xcode Debug Simulator build各exit0、QA iOS27.0へinstall/launchし実CUA操作。5生成設定を保全・復元、unexpected0/source不変。モモcard→方針/任意予想、Protect開始/停止保持/再開→14行動4人生存→比較/再試行、同fixtureのAttack→14行動3人生存→両比較を実観測。native両full hash一致、かな「か」のcomposition/keyboard回避・dismiss/配置復帰/結果保持を確認（別候補への変換成功は未確認）。private録画Protect97.180秒/Attack74.768333秒、1206×2622/h264、Attackの12.324→34.508秒をQuickTime通常再生で観測。全frame目視/実iPhone性能/Human試遊とはしない。

rootはAttack約12秒の後列HPbarと前列シロの頭/顔付近の接触を残存欠陥として記録。独立4画像reviewerは同stillで接触を確認せず、同色barの密集時所属不確実性を指摘。意見差を残し、全可読性PASSにしない。ASTC解凍2警告/16bit shadow depth fallbackあり、当該flowでcrash/exception観測なし。全Editor結果は14/14・8/9のまま、既存矩形検査未解決。R2 V0 FAIL、新ASC/TestFlight/実iPhone/Human品質未検証。localSimulator bundle0.1.0(5)を旧Apple build5の更新と扱わない。[source・binary・媒体SHAと限界](evidence/hq-ref/integrated-ui-native-observation.json)。画像/動画はowner-local、公開はtext/hashのみ。


## 2026-10-23 HP strip upper-body occlusion repair

Native48cdc6c動画の接触観察から追加閉ループ。全身矩形でHPstripを隠す第一案は初期敵HPを消すため棄却。第二案は別人物の上部65%保護領域との接触時だけ抑制し、初期6HPを保持。追加したinitial6検査を診断角度galleryにも誤適用したrun14/7は失敗として保全し、通常ProductFlow baselineへ移して再実行。runtime不変の最終f7c09f5aは新全Edit14/14・Play8/9、元からの全mesh X/C重複step0だけFAIL。既存検査緩和なし。新foreground上部保護・通常初期6HP・両fullhash/exactevent/HP/death/retry/keyboard/mouse/touch/pause/比較/別予想保持はPASS。Core/Art/private4skin差分0。rootと独立local reviewerは前後実画像を比較、最終4場面をroot再閲覧。局所修正としてDraft保持、同色bar所属/密集/一時非表示のtradeoffとR2 V0 FAILは残る。原画水準・Human品質・矩形gate達成とはしない。公開はsource/hash/XMLのみ、private画像/動画はowner-local。新修正sourceのSimulatorは次に検証し旧48cdc6c結果を転用しない。詳細`evidence/hq-ref/integrated-ui-review.md` / `integrated-ui-evidence.json` / `health-occlusion-{editmode,playmode}.xml`。


## 2026-10-24 Fresh HP-repair native observation

Runtime2abff2d: new Unity6000.3.25f1 export/Xcode Debug Simulator build exit0; QA iOS27.0 install/launch and actual CUA input. Initial6HP, Attack movement/pause/hold/resume/14actions3alive/comparison/retry, Protect policy/Japanese kana composition/keyboard avoidance/dismiss/restoration/result retention/14actions4alive/both comparisons observed. Both full native hashes match. Generated5settings restored, unexpected0, tested frozen source unchanged. No prior48cdc6c native success transferred.

Private343.550s1206x2622/h264 recording with live temporal observation and sampled20/25/30s. QuickTime open timeout means no successful new-file playback claim. Paused HP/pose visually held; broad ROI RGB equality false, not global-pixel-freeze evidence. ASTC decompression2warnings/shadow16bit fallback; no observed exception/crash in this flow. Local0.1.0(5) is not a new ASCbuild5. Full Editor remains14/14 and8/9 with original whole-mesh failure; R2FAIL/physical-iPhone/Humanquality/newTestFlight unresolved. [Exact source/binary/media SHA and limits](evidence/hq-ref/health-occlusion-native-observation.json).


## 2026-10-24 Party emphasis controlled experiment

Companion height3.0→3.45 with fixed feet/camera/Core/RGBA/UI produced eight new Unity390×844 images. Initial UPM IPC startup failure retained; identical-source retry7f82e72c passed filtered Edit0/Play1 including both full fixed hashes, displayed event equality and normal initial6HP. This is not full-suite verification. Root/local independent pixel review and actual Astra five-image review found only local face gain; central crowding and whole-screen floor/sky dominance remain. Root rejected for whole-screen priority and restored both task-owned C# files byte-identically to8d3cec9. Retained runtime2abff2d still has full Edit14/14, Play8/9 (original whole-mesh failure), previously observed native evidence; no new-source native claim. R2FAIL, Human/iPhone/TF pending. [Pilot source/capture SHA and decision](evidence/hq-ref/party-emphasis-evidence.json). Private PNG/patch/log/HTML are owner-local, not published. A separate existing-Distant-layout prototype is pending; no quality result claimed.


Distant-layout pilot406fcbef: Configure0, filtered Edit0/Play1pass and8fresh captures; overall job failed postrun guard on regenerated Scene IDs. Scene equality after bijective local-ID renaming and unchanged code/shader/OBJ manifest were checked before recovering target-job-mtime captures. Root/independent pixel review reject scattered plinths and unsupported flowers. Restore all3 task-owned source/generated files to8adbdc2, Unity diff0. No new fullsuite/Simulator result on this rejected candidate. Original supported-arch Blender source gate pending; initial source launch failed from missing temporary tool stdlib/OCIO, exact official tool repair running, no art outcome claimed. See party-emphasis-evidence.json.


## 2026-10-24 Existing main-island arch: structural repair

The existing ring discarded its calculated vertical profile and emitted zero authored Z thickness. Source A closed each stone but left visible air gaps; root rejected it before Unity. Source B uses closed bevelled elliptical-sector voussoirs sharing radial bearing faces, with both piers on a common rear-rim footing. Only Limestone/Cliff/Detail geometry and generated meshes change; the other8 generated OBJ files are byte-identical. Core, camera, actor dimensions,4approved skins, floor, HUD, events and controls remain unchanged. Three outcome regressions cover closed positive-volume stones, adjacent bearing contact and an open passage. Editable Blender source was saved, reopened and rendered privately.

Root compared actual390x844 baseline/pilot images and rechecked four fresh full-suite frames. Actual Astra adviser viewed eight before/after setup/policy/counter/guard images. Disconnected flat pieces now read as a continuous arch with depth and supports joined to the main island. This is a limited structural improvement: no demonstrated party-emphasis gain; uniform toy-like masonry, broad floor, large sky gaps and flat water remain. No new face/HP/UI obstruction observed in inspected states; not every legal pixel/frame. Retain this correction only as a Draft review candidate, R2 V0 FAIL and Human quality unverified.

Full jobfe32f058: Unity6000.3.25f1 Edit14/14, Play8/9; geometry3/3; both full fixed hashes, actual ProductFlow/event order/HP/pause/prediction/comparison/retry pass. The unchanged whole-mesh separation test still fails at step0 (first A/B pair, baseline first X/C). Raw job exit2 is preserved, no tolerance or criterion relaxed. Source/mesh/Scene/skin guard unchanged, eight fresh captures. New Simulator for the committed source is pending; prior2ab native success is not transferred. No new TestFlight/archive/upload/physical-iPhone/Human result. [Exact source, result, review and media hashes](evidence/hq-ref/main-arch-evidence.json); raw main-arch-editmode.xml / main-arch-playmode.xml. Private comparison HTML, editable .blend, images and logs remain owner-local under `_userwork/hq-evidence/2026-10-24-party-emphasis/`; no cross-session sharing success is implied.


## 2026-10-24 Fresh native main-arch observation

Exact runtime a74acb3082beae2d4c174bd5f0640f3dbf8b5f73: Unity6000.3.25f1 export and Xcode Debug Simulator build exit0; known5 generated settings preserved/restored, unexpected0, frozen source unchanged. QA iOS27.0 install/launch and actual CUA operations: initial6HP, Attack start/counter/pause/hold/resume/death/14actions3alive/comparison/retry; Protect same initial fixture, Japanese on-screenか composition→visibleかつ candidate selection→confirm/dismiss/layout restoration→prediction retained in14actions4alive/bothcomparison. Both native full frozen hashes match in fresh runtime log. New arch remains structurally readable in observed states; no arch-caused face/HP/UI obstruction observed. Keyboard dock temporarily covers upper architecture; not alllegalcells/allframes visibility proof.

Private recording331.728333s1206x2622/h264 accompanies bounded live temporal observation, not everyframe or new-file normal playback. Two ASTC decompression warnings and16bit shadow depth fallback remain; no exception/crash observed in flow. Simulator0.1.0(5) is not new Applebuild5. Fresh ASC /apps read redirects to login authResult=FAILED with shell/spinner; current build/compliance/group unverified, no credentials bypass/change. No new archive/upload/TestFlight/physicaliPhone/Human quality. Existing Editor14/14・8/9 failure and R2 V0 FAIL remain. [Source/binary/results/media hashes and limits](evidence/hq-ref/main-arch-native-observation.json). Private media stay owner-local; no successful cross-session sharing claim.


## 2026-10-24 Original-derived environment parts — bounded grounding candidate

Humanの原画要素をパーツ化して載せる指示により、byte一致のprivate原画をローカルSVG輪郭・UV meshで選択する2領域（柱/ランタン/花蔦、青旗/箱）を実制作。原画/承認4人のRGB、Core、camera、HUD、床は維持。画像/輪郭/meshは既存ignored Private内、公開Gitはコードとtext/hash証拠のみ。

A実Unityはfiltered Edit0/Play1・8fresh390×844・両fixedhash/sourceguard通過でも、root/Astra実画像で空中の足元/空帯/床重複を棄却。blank/stale/重なったsource previewは証拠失敗として保存し、camera分離・Mesh API更新・横並び表示と輪郭を修正。source C実描画後、独立足元pivotを非プレイ外縁へ接地したBを実Unity再実行。B job0bb45c80はConfigure0・filtered Edit0/Play1・8fresh画像・両fixed結果・source/original不変。rootはbefore/A/Bとsetup/policy/heal/death/guard/counter実画像で接続と輪郭除去の局所改善を確認。Astraは原画/baseline/A/B計7実画像で全検証への暫定保持を助言。新しい顔/HP/操作遮蔽は確認画像で見当たらないが全frame証拠ではない。

原画由来の濃密で暗い陰と淡い既存床の画風差、硬い葉先、全体の統合不足は残る。2領域だけを全検証候補とし、増殖しない。全suite job43790aba完了、Edit14/14・Play8/9。既存JapaneseSafeAreaBattlePreservesFrozenEventsAndBothResultsはstep0 C/Y全quad矩形接触でFAIL。他8件（両fullfixedhash/表示event/通常操作/HP/death/再試行等）はPASS。sourceguard不変、8fresh画像を保存。rootは新setup/counter/比較も実閲覧し、2領域の接地/輪郭改善だけをDraft候補として保持。全体品質や全テスト成功とはしない。既存全quad矩形検査を緩めない。実行sourceはHEADf8bfbf8＋各frozen source/Scene/private SVG・meshでありclean commitと混同しない。新partsのSimulator/TestFlight/実iPhone未検証、R2 V0 FAIL。

[各試行と実画像SHA](evidence/hq-ref/reference-parts-evidence.json)。owner-local `_userwork/hq-evidence/2026-10-24-reference-parts/` にsource SVG、原画byte-copy、patch/manifest、実PNG/XML/log、root/Astra reviewを保持。local pathは別sessionへの共有成功を意味しない。

公開全結果XML: `reference-parts-editmode.xml` / `reference-parts-playmode.xml`。ignored原画/SVG/meshとUnity生成GUID metadataはowner-local `retained-private-assets/` とSHA manifestに保持し、Gitだけで復元できるとは扱わない。新parts Simulatorは新commitから別検証し、旧a74結果を転用しない。


Fresh original-parts native source `99e2b32055c7b3c4c6a6f5d82a89ef1195591fd9`: Unity6000.3.25f1 export/Xcode Debug Simulator build各exit0。既知5生成設定だけ復元、unexpected0、全source/private asset不変。QA iOS27.0へ新binaryをinstall/launchし実CUA操作。初期6HP、Protect停止保持/再開→14行動4人生存→比較/再試行、同fixtureのAttack→14行動3人生存→両比較を観測。かな「か」→候補「かつ」→確定/dismiss/配置復帰→Attack結果への予想保持を確認。新native両fullhash一致。

private録画347.351667秒/1206×2622/h264を保存。正確な今回ファイルをQuickTime通常再生260.3229→292.3861秒で確認。live操作と再生の限定観測であり全frame/全合法セルの遮蔽検証ではない。原画由来2部品の接地/輪郭改善はnativeでも見えるが、床との画風差・全体品質不足は残る。ASTC解凍2警告/16bit shadow depth fallbackあり、当該flowのcrash/exception観測なし。新TestFlight archive/upload/distributionなし、local0.1.0(5)は旧Apple build5の更新ではない。R2 V0 FAIL/全quad接触FAIL/Human/実iPhone未検証を維持。[新source/binary/媒体SHAと観測限界](evidence/hq-ref/reference-parts-native-observation.json)。


## 2026-10-25 — Human選択1：広い同一fieldの探索試作

PR21 Draft HEAD464516eからのtask-owned差分。Humanは複数の部屋/通路を実際に探索するfieldを選択した。6部屋/31×27・既知床タップ・到達/発見停止は試験条件。旧5×5/初期6体/2敵/固定2traceを変えず、新遭遇/報酬/能力/階層/完全G2は含めない。

- 最終実行：Unity6000.3.25f1/Metal、full job1e6d1411。**Edit21/21、Play11/12、新探索Play3/3 PASS**。全体exit2。元のstrict全quad分離検査だけstep0C/XでFAIL、assertion緩和なし。旧G1scene/G1Battle/GridPosition/private PNGのbyte guard・実行後frozen source一致。
- 同位置/HP/生死からの探索、実EventSystem入力で6部屋center巡回/帰還、一定倍率camera、停止保持/再開/発見/到達/再試行地図reset、Attack3人生存/非復活、未知入力拒否/決定論を検証。既知選択枠は未知の自動通路終端を表示しない。
- 最終UI回帰はPolicy→keyboard回避→ClosePolicy→Details→Closeの実hitと地図非表示/復帰、予想/戦闘state不変。新21枚の390×844探索/方針/記録画像を保全。
- 最初のnative起動shader欠落を実画面/logで検出し、scene参照済materialへ修復。続いてmapが退避した予想欄右側を覆う問題をnativeIMEで検出し、方針/modal中のmap非表示へ修復。失敗試行を除去せず記録。
- 最終専用native export/build各0、生成4設定を実行前へ復元/unexpected0/source不変。QA iOS27.0へbinary`fcd44ee9373ae4ca1fb00409d95a3c27edd036ffccfa3185dda4e0c629405eba`を実install/launch。地図と予想欄の重なり解消、かなか→候補かつ→確定/解除/保持、Policy/記録の地図復帰、Protect14行動4人生存/fresh固定hash/同field橋移動/新部屋発見を実CUA確認。CaptureKeyboardはoffへ復元。
- 直前native39c8adccは別source証拠として、Protect/Attack両fullhash、4/3人生存の探索、移動pause保持/再開/到着、比較/再試行/IMEを実観測。最終nativeでAttack/全6部屋/pause/retryを再実施したとは扱わない。Editorの最終両条件/全6部屋検査とは区別。
- private640.130秒1206×2622/H264録画SHA256`b5e348917906d8b87ee1ed721de7b1f3cf22fa07b3f7fddf366825445db42030`は直前native。QuickTimeで正確file URLと140→219秒通常再生を確認し、別途ライブの移動/停止再開を限定観測。全640秒全frameの目視保証ではない。
- Root/Astra実画像reviewで局所的な接続/選択表示/浮遊部品除去を確認。均一床/単純側面/空の部屋、通路側面tapの不成立と入口の伝わりにくさ、青/金二重枠は残る。**R2 V0 FAIL**、Human品質/実iPhone未検証。新Apple archive/upload/本人配布は未実施、Simulator0.1.0(5)を旧Applebuild5更新と混同しない。

[画像を含まないSHA/試行記録](evidence/hq-ref/field-exploration-evidence.json) / [敵対レビューと再現](evidence/hq-ref/field-exploration-review.md)。private原画/4人/Unity PNG/動画はowner-local `_userwork/hq-evidence/2026-10-25-field-parts/` のみに保存し、公開GitHubへ含めない。ローカル所在は別セッション共有成功ではない。実行sourceは`d521d32389c42f0987558af667084dc26c0eb8bb`。commit後に同JSONの全48file SHA manifestと再照合し差分0。後続の証拠専用commitはruntimeを変更しない。
