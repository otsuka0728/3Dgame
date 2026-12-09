# 3Dgame（お宝パーティーゲーム）

## どんなゲーム
- 3Dの見下ろしパーティーゲーム。舞台はお城の中
- お宝を拾うほど重くなって遅くなる（欲張るほど不利）
- 将来は2〜4人で奪い合う（まずオフライン、いつかオンライン）

## シーン（Build Settings の順番）
- 0 = `TitleScene`：タイトル画面 → どのボタンでもスタート
- 1 = `3DGameMainScene`：ゲーム本体

## 今できていること
- **タイトル画面（TitleScene）**：メニュー式。タイトル「お宝どろぼう」（仮）の下にボタンが5つ（スタート／あそびかた／設定／クレジット／やめる）
  - 画面の切りかえは TitleScreen.cs（シーンの `TitleManager`）。画面は `TitleCanvas` の MainScreen・JoinScreen・HowToScreen・SettingsScreen・CreditsScreen
  - 選ぶ：スティック・十字キー・矢印キー・マウス（乗せると選ぶ）。決定：下ボタン・Enter・クリック（EventSystem の InputSystemUIInputModule）。戻る：右ボタン・Esc（TitleScreen が見ている）
  - ボタンの見た目と音は MenuButton.cs：選んでいるボタンは大きく（1.14倍）、金色になり、金のふちと ▶ が出る
  - 効果音は MenuSound.cs（`TitleManager` に付いている）。今は仮の音：選択＝コイン（高め）／決定＝得点増／戻る＝得点減／参加＝お宝／カウント＝コイン／開始＝得点増
  - 参加確認画面（JoinScreen.cs）：「スタート」で出る。2段階
    - ①人数えらび：「あそぶ人数」1・2・4人と「CPU」の数（合わせて最大4人）、「ルール」個人戦／チーム戦 →「参加をうけつける」。どれも GameSettings に保存
      - チーム戦は、人と CPU を合わせて4人のときだけ選べる（それ以外は個人戦だけ）。チーム戦のときはカードが 1P・3P｜2P・4P の順に並び、チームの色になる
    - ②参加：選んだ人数ぶんのカードに「ボタンを押して参加」。押した順に 1P・2P…になる
      - キーボードは2人まで分けられる：W A S D Q E で「WASD」の人、矢印キーで「矢印」の人
      - コントローラーは何台でも（右ボタン・Start 以外のボタンで参加）。台数ぶん自動で割り当て
      - 全員そろうと 3・2・1・スタート！ → 3DGameMainScene。参加した人が Space／Enter／Start を押すと、そろってなくても開始（空いた枠は CPU）
    - CPU の枠は「CPU」と出る（CPU の動きはまだ。今はその場に立っているだけ）
    - 戻る：②なら①へ、①ならタイトルへ（カウント中も戻れる）。マウス用に「もどる」ボタンもある
  - 決まった参加者は MatchSetup.cs（static）に入れて、ゲーム本体の PlayerSlotManager が読む。キーボードの人が1人だけならキーボード全部（WASD・矢印どちらでも）で動かせる
  - あそびかた（HowToScreen.cs）：3ページをページ送りで見る（←→・A/D・十字キー・スティックの左右・L/R・画面の ◀ ▶。端から進むと反対の端へ）
    - 1ページ目「目的」：試合のスクショ＋4つの手順／2ページ目「操作方法」：左に1Pキーボードのまとめ、右に2Pコントローラーの絵／3ページ目「ギミック」：8つのカード（スクショ付き）
    - コントローラーの絵は `Assets/UI/ps5_white.png`（元の `Assets/UI/ps5.jpg` の白背景を透明に、線を白にしたもの）。実際に使うボタン（左スティック＝移動、十字キー＝選ぶ、×＝決定、○＝戻る、L1/R1＝ページ送り）だけに金の線とラベル
    - スクショは `Assets/UI/HowTo/`（ゲーム本編で撮ったもの。ギミックを変えたら撮り直す）
  - クレジット（CreditsScreen.cs）：素材の一覧。中身は `CreditsScreen` の entries（Inspector で書きかえると画面の行も変わる）
    - BGM・効果音の作者とサイトは「確認中」（分かったら entries を書きかえる）。3Dモデル・UI・フォントは各フォルダのライセンスから書いた
  - 設定（SettingsScreen.cs）：BGMの音量・効果音の音量（10%ずつ、バー付き）／コントローラーの振動 ON/OFF／フルスクリーン ON/OFF／試合時間 60・90・120秒／ステージ ランダム・えらぶ（えらぶときだけ、どのステージか選べる）
    - 1行ずつ ChoiceSelector.cs：上下で行を移る、←→で値を変える、決定・クリックで次の値（マウスは左半分で前・右半分で次、バーは押した所の値）
    - 値は GameSettings.cs（PlayerPrefs）にすぐ保存。次に起動しても残る
  - やめる＝ゲーム終了（エディターでは何も起きない）
- **設定（GameSettings.cs）**：ゲーム本編はここを読む
  - 試合時間 → GameManager（`useSettingsMatchTime` が ON のとき。`MatchLength` にこの試合の長さが入る）。タイマーの数字は3桁でも枠に入るよう自動で小さくなる
  - 暴れるカメラ・巨大お宝の出る時間は「60秒のときの値 × 試合時間/60」にずらす（いつも真ん中あたり。ラスト10秒の2倍は、いつも残り10秒から）
    - 例：90秒＝暴れるカメラは残り42〜49.5秒、巨大お宝は66〜75秒と18〜24秒／120秒＝56〜66秒、88〜100秒と24〜32秒
  - 音量 → SoundManager・MenuSound・Bomb の音に掛ける／振動 → FeedbackManager／ステージ → StageManager（テスト用の Fix Pattern が ON ならそちらが先）
  - 背景は金の宝箱・金貨の山・たいまつ。カメラがゆっくり回る（TitleCameraOrbit.cs）。フォントと色は得点UIと同じ
- **画面のUI**：Dela Gothic One（白文字＋黒縁）。1P青・2P赤のパネル（得点・お宝アイコン×所持）、金の丸枠のタイマー
  - 得点が増えると数字がぽよんと大きくなる（UIPopOnIncrease.cs）。残り10秒でタイマーが赤く点滅（TimerWarning.cs）
- **外周の飾り**：宝物庫の広間（`Stage/OuterDecor`）。床は OuterHallFloor.cs がシーンを開いたときに組み立てる
  - そのため `floor_tile_large.fbx` は Read/Write を有効にしてある（切るとプレイ中に床が消える）
- **見た目（ルールには関係しない）**
  - 陣地の飾り（`Stage/BaseDecor`）：板の上に KayKit の宝箱・金貨の山、壁に同じ色の旗、陣地の色の明かり1つずつ。当たり判定なし（通り道をふさがない）
  - 光るお宝：Global Volume（`Assets/Settings/SampleSceneProfile.asset`）の Bloom＝しきい値0.95・強さ0.9
    - お宝の金・宝石のマテリアル（POLYBOX の m_treasure_gold_A、m_treasure_gold_A 13、m_treasure_chest_gems_blue 2、m_treasure_chest_gems_green 1）に光（Emission）を入れた
    - 足元の輪（Assets/Materials/Treasure/Glow_*）は色を1.6倍にして光らせている
  - ライト：太陽（Directional Light）1.3、環境光0.65で少し暗め。外周のたいまつ8つは強さ4.5・範囲4.6。ライトは全部で11個（太陽1・たいまつ8・陣地2）
  - 床の色：StageManager の各パターンの `floorColor` で、ステージの床タイルの色を少し変える（からくり部屋＝あたたかい石、迷路＝こけの緑、広場＝砂色、柱の森＝青白い石）
- **ギミック「暴れるカメラ」（CameraChaos.cs、シーンの `CameraChaos`）**：試合の真ん中あたりで1回だけ
  - 残り28〜33秒のどこか（ランダム）で発動。その2秒前に「カメラが暴れるぞ！」と予告（`Canvas/CameraChaosWarning`）
  - 発動中の10秒間、ギミック用カメラ `ChaosCamera`（CinemachineCamera）がステージの上をゆっくりランダムに動き、ズームも少し変わる。映っていないプレイヤーへのヒントは出さない
  - 切りかえは Priority（ふだん0、発動中30。いつもの `GameCamera` は20）。切りかえは CinemachineBrain が2秒でなめらかにつなぐ
  - 速さの上限は maxMoveSpeed（3.5）。テスト用に、CameraChaos の右クリックメニュー「今すぐ発動（テスト用）」で発動できる
  - 終わるのは残り18〜23秒なので、ラスト10秒のお宝2倍とは重ならない
- **ギミック「泥沼床」（MudPatch.cs・MudWalker.cs）**：乗っている間だけ遅くなる茶色い沼
  - 遅くなり方は掛け算：今のスピード（moveSpeed、所持の重さで決まる）はそのままで、動かすときに PlayerMove.SpeedMultiplier を掛ける
    - 倍率 = 0.6 − 重さ×0.01（いちばん遅くて 0.45）。何も持っていない人は0.6倍、重い人ほど遅い
    - 重さは PlayerMove.HeavyPoints（回復アイテムで軽くなった分は入らない）。回復アイテムの仕組みはさわっていない
  - 泥沼から出たら、すぐ倍率1に戻る
  - 見た目：茶色い沼（ふち・ぬれた所・ぷくぷくの泡）。乗っている人の足元から泥のしぶき（`Assets/Prefabs/Effects/MudSplash.prefab`）。重い人ほどキャラが少し沈む（見た目だけ、いちばん深くて0.26）
  - 当たり判定は使わず、だ円の中かどうかを計算で調べる（壁ではないので通れる。お宝の湧き・爆弾のじゃまもしない）
  - プレハブは `Assets/Prefabs/Gimmicks/MudPatch.prefab`（大きさは MudPatch の size）。プレイヤー2人に MudWalker を付けてある
  - 置き場所（ステージ配置のプレハブの中、どれも左右・上下に鏡写し。陣地の入口・細い通路の出口はふさがない）
    - からくり部屋：真ん中に1か所（3.2×2.2）／広場：真ん中に1か所（3.6×2.6）
    - 迷路：(±2.0, ±1.35) の4か所（1.3×1.2）
    - 柱の森：(±2, ±2) の4か所（2.2×1.4）
- **手ごたえ（FeedbackManager.cs、シーンの `FeedbackManager`）**：得点や所持はさわらず、見せるだけ。PlayerMove から呼ぶ
  - お宝を拾う：頭の上に「+点数」がポンと出て、上がりながら消える（FloatingText.cs、ひな形は `Canvas/Popups/PopupTemplate`。お宝2倍中はオレンジ。3人以上のときは上に「3P」などの色つき文字）
  - ぶつかる：画面が少しだけ揺れる（Cinemachine Impulse。`GameCamera` に ImpulseListener、FeedbackManager に ImpulseSource。強さは DefaultVelocity と shakeForce）
    - カメラは `GameCamera`（CinemachineCamera、今までと同じ位置・向きで固定）が Main Camera を動かしている
  - ぶつかる：コントローラーの人だけ、自分のコントローラーが0.18秒振動（PlayerMove.AssignedGamepad）
  - 陣地に持ち帰る：金貨が飛び散る（`Assets/Prefabs/Effects/CoinBurst.prefab`。持ち帰った点数で数が増える、8〜36枚）
- **チーム戦（4人のとき、2対2）**：左チーム＝1P・3P（青系：1P 青・3P 水色）、右チーム＝2P・4P（赤系：2P 赤・4P ピンク）。陣地が同じ側どうし
  - ルールは GameManager：`TeamMode`・`IsSameTeam()`・`GetTeamScore()`・`GetWinnerTeam()`・`GetTeamMvp()`。得点は1人ずつ持っておき、チームの合計で勝負（同点は引き分け）
  - お宝は味方の陣地に持ち帰っても得点（Base.cs）。味方どうしでぶつかっても何も落とさない（押し合うだけ。音・揺れもなし）。敵とぶつかったときは今までどおり
  - 王冠は、勝っているチームでいちばん得点を取った人に出す（チームが同点・味方どうしが同点なら出さない）
  - 画面：タイマーの左右に「左チーム／右チーム」のパネル（`Canvas/TeamScore_Left・Right`。合計を大きく、その下に1人ずつ小さく）。四すみのパネルは所持だけにして小さくする
  - 見た目：3P・4P の足元の輪・陣地の床は Base3TeamMaterial（水色）・Base4TeamMaterial（ピンク）、旗は味方と同じ色、明かりもチームの色（PlayerSlotManager.ApplyTeamLook）
  - リザルト：カードを 1P・3P｜2P・4P に並べ、上にチームの合計。「○○チームの勝ち！」と出して、勝ったチームでいちばんかせいだ人に「MVP」（同点なら持ち帰り1回の最高点が多い人）。負けたチームは暗くなる
  - ラスト10秒の2倍・巨大お宝・泥沼・暴れるカメラ・爆弾などはそのまま
- **ローカル対戦（1〜4人）**：1P 青・左下／2P 赤・右上／3P 黄・左上／4P 緑・右下の陣地
  - 2人のときは今までどおり対角の2つ（1P・2P）だけ。3P・4P のプレイヤー・陣地・壁・飾り・得点パネルはかくれる
  - PlayerSlotManager.cs（シーンの `PlayerSlotManager`）が開始前に、人数ぶんだけ出して操作を割り当てる。3人以上なら得点パネルを各陣地の角へ
  - PlayerMove.cs の `playerIndex`（0〜3）と `inputDevice`（Keyboard／KeyboardWASD／KeyboardArrows／Gamepad／Cpu）。コントローラーはあとからつないでもOK、使われていない台を自動で取る
  - 色は MatchSetup.ColorOf()（個人戦は PlayerColors、チーム戦は TeamPlayerColors）。陣地のマテリアルは Base3Material（黄）・Base4Material（緑）
  - エディターでゲームシーンから直接再生したときは、1P キーボード＋2P コントローラーの2人になる
- **プレイヤー移動**：Rigidbody＋Input System（PlayerInputにも対応）
- **持ち帰り制**：お宝を拾うと「所持」になり、自分の陣地（Base.cs）に入ると得点になる。スピードも元に戻る
- **スピード**：今の所持の点数で決まる（5 − 所持×0.2、いちばん遅くても minSpeed）
  - 点数が減れば速くなる。遅くなり方は PlayerMove.cs の `slowPerPoint`
- **お宝（Treasure.cs）**：金貨1点／宝石3点／王冠5点／宝箱10点
  - 宙に浮いて回り、足元が種類ごとの色で光る。プレハブは `Assets/Prefabs/Treasures/`
- **湧き（TreasureSpawner.cs）**：ランダムな場所に湧く。シーンに2つ置いている
  - `TreasureSpawner`：お宝を1.5秒ごと。全部で15個まで（宝箱1・王冠2・宝石4まで）
  - `ItemSpawner`：爆弾（2個まで）と回復アイテム（1個まで）を5秒ごと
  - 陣地のまわり・動く壁の通り道・壁や障害物の上には湧かない
- **ぶつかり**：プレイヤー同士が勢いよくぶつかると、2人とも所持が3点減る（1秒間は続けて減らない）（巨大お宝を持っていたら、それも落とす）
- **巨大お宝（GiantTreasure.cs・GiantTreasureSpawner.cs、シーンの `GiantTreasureSpawner`）**：試合中に2回だけ出る、大きくて重いお宝
  - 出る時間：残り44〜50秒のどこかと、残り12〜16秒のどこか（暴れるカメラ・ラスト10秒の「お宝2倍！」と重ならない）
  - 出る場所：ランダム。陣地のすぐ近く・壁や障害物の中・動く壁の通り道には出ない
  - 出たら真ん中に「巨大お宝出現！」（`Canvas/GiantTreasureAnnounce`）。音は「お宝」を低くした音＋得点増（SoundManager.PlayGiantAppear。`giantAppearSound` に別の音を入れれば差しかえ可）
  - 点数10点（ラスト10秒に拾えば20点）。重さは宝石5個分＝15点ぶん（それだけ持つとスピード5→2）
    - 重さは PlayerMove の WeightPoints で計算（ふつうのお宝は点数＝重さ、巨大お宝は `weightPoints`）。巨大お宝は1人1個まで
  - 持つと頭の上に乗って見える。1位の王冠はその上に出る（LeaderCrown の giantExtraHeight）
  - ぶつかられる・爆弾に当たると、1個の巨大お宝のまま近くに落ちる（壁の中には落ちない。落とした人は1秒拾い直せない）。ふつうのお宝の減り方は今までどおり
  - 陣地に持ち帰ると、ほかの所持といっしょに得点になって消える
  - 見た目：POLYBOX の金貨の大袋を約2.5倍（`Assets/Prefabs/Treasures/Treasure_Giant.prefab`）。金貨が光る（`Assets/Materials/Treasure/Giant_Gold.mat`）、足元に大きい光の輪（Glow_Giant）
  - テスト用：`GiantTreasureSpawner` の Inspector の「今すぐ巨大お宝を出す」ボタン（プレイ中だけ。2回の数には入らない）
- **爆弾（Bomb.cs）**：ステージを歩き回る。お宝を持った人が近くにいると追いかける
  - 触れると所持が5点減って、爆発エフェクト（`Assets/Prefabs/Effects/BombExplosion.prefab`）が出る
  - 陣地のまわりには入らない
- **回復アイテム（SppedItem.cs）**：今の所持の分だけ軽くなる（スピードが元に戻る）
- **効果音（SoundManager.cs、音は `Assets/Sound/`）**：ゲーム本体のシーンの `SoundManager` に割り当ててある
  - ぶつかり＝爆発1／陣地で得点＝得点増／所持が減る＝得点減／コイン＝コイン／ほかのお宝＝お宝
  - 残り10秒から制限時間タイマー、残り5秒から倍速の音（くり返し）。爆弾の爆発音は Bomb.cs が鳴らす
  - BGM（パーティーはハチャメチャ大騒ぎ、約36秒）：ゲーム開始で流れ、つなぎ目なくくり返す。残り10秒で少し速くなり、時間切れでふわっと消える
- **GameManager.cs**：タイマー（設定で60・90・120秒）・4人分の得点・持ち帰った回数・1回の最高点・所持の表示・勝敗（引き分けあり）・リトライ
  - 盛り上げの決まりもここ：`doubleTime`（残り10秒）から `treasureMultiplier`（2倍）。`GetLeaderIndex()` で今の1位（同点なら -1）
- **盛り上げ：ラスト10秒お宝2倍**：残り10秒から、拾ったお宝の価値が2倍（金貨2・宝石6・王冠10・宝箱20）
  - 始まると真ん中に「お宝2倍！」が大きく出て、そのあとタイマーの下に「お宝2倍中」（DoubleTimeUI.cs、`Canvas/DoubleTime`）
- **盛り上げ：1位に王冠**：今1位の人の頭の上に王冠が浮いて回る。同点・0点のときは出ない（LeaderCrown.cs、シーンの `LeaderCrownManager`）
  - 王冠は POLYBOX の王冠を使ったプレハブ（`Assets/Prefabs/Effects/LeaderCrown.prefab`、当たり判定なし）
- **リザルト画面（ResultScreen.cs、`Canvas/ResultPanel`）**：TIME UP! → 人数ぶんの得点カードが出て（3人以上は小さく並べる）数え上げ → 「○Pの勝ち！」と WIN! → 「もう一度遊ぶ」
  - カードに得点・持ち帰り回数・1回の最高点。負けた人のカードは暗くなる。勝った人のカードはいちばん手前。出ている間はゲーム中の得点パネルとタイマーをかくす
- **ステージ**：お城の部屋（横17×縦11マス）。陣地は四すみ
  - 陣地はL字の壁で囲み、入口は2つ（`Stage/InnerWalls/BaseWalls_1P〜4P`。3P・4P は 1P の壁を鏡写しにしたもの）。床・外壁・陣地はシーンに固定
- **ステージの配置（StageManager.cs）**：中の壁・障害物の配置を、ゲーム開始時に4種類からランダムで1つ出す（前回と同じものは続けて出ない）
  - プレハブは `Assets/Prefabs/StageLayouts/`：からくり部屋（Layout_Standard：動く壁2枚・柱4本・樽）／迷路（Layout_Maze）／広場（Layout_Plaza）／柱の森（Layout_PillarForest）
  - どれも左右・上下に鏡写しの形（4つの陣地から見て同じ条件）。どの陣地からも全部の湧き場所へ行けて、通路は2人がすれ違える幅（1.6以上）
  - 陣地のまわり（四すみ）と陣地の入口には物を置かない
  - 開始時に「ステージ：迷路」のように名前が約2秒出る（`Canvas/StageNameText`）
  - はじめから置いてあるお宝・アイテムが配置の壁と重なったら消す
  - テスト用：シーンの `StageManager` で「Fix Pattern」を ON にして、番号（0=からくり部屋、1=迷路、2=広場、3=柱の森）で固定できる
- 日本語UI（TextMeshPro）、URP

## これからの順番
1. ~~持ち帰り制：お宝は陣地（角）に持ち帰って初めて得点~~（済）
2. ~~ローカル対戦（PS5コントローラー＋キーボード。1〜4人、空き枠は CPU）~~（済。CPU の動きはまだ）
3. 体当たりで相手のお宝をばらまく（今は「ぶつかると所持が減る」まで。ばらまきはまだ）
4. ~~お宝の湧き場所・柱などステージ作り~~（済）
5. ~~盛り上げ（ラスト10秒お宝2倍、1位に王冠）~~（済）
6. ショップ：得点（お金）で爆弾などを買える。買うと得点が減る
7. ~~タイトル画面~~（済。タイトル名は仮の「お宝どろぼう」なので、あとで決める）
   - メニュー化：①メニューと参加確認（済）②あそびかたとクレジット（済）③設定（済）
8. CPU の動き（参加確認で CPU にした枠を動かす。PlayerMove の inputDevice が Cpu の人）

## 作業ルール
- 作業の前に git commit
- 1回に1つの機能だけ。終わったら止まって報告
- 得点・タイマー・勝敗は GameManager に集める（あとで対戦・オンラインにするため）
- シーンを変えたら保存する
- ファイル名は勝手に変えない
- 説明は日本語で、短く分かりやすく
