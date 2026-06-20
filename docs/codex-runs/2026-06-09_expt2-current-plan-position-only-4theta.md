# Experiment 2 Current Plan: Position-only 4-theta two-convex discrimination

Date: 2026-06-09

## 1. 位置づけ

Experiment 2 は、空中超音波触覚によって提示される2つの仮想凸面について、参加者が「1つ」と感じるか「2つ」と感じるかを測定する実験である。

主従属変数は以下である。

```text
two-convex discrimination threshold [mm]
```

ここでの閾値は、2つの凸面中心間距離 `d` に対して、参加者の判断が「1つ」から「2つ」へ切り替わる境界を表す。

## 2. 添付計画からの主な変更点

添付された `Expt2-Plan-260606.md` は、最終的には以下の設計を想定していた。

```text
W = 10 mm
theta = 30°, 60°, 90°
method = Position / Strength
tracks = 3 theta × 2 methods × 2 starts = 12 tracks
d range = 0..64 mm
Practice = 4 trials
Break = after Stage 0 and Stage 2
```

現行実験はこれと大きく異なる。現在の実装上の設計は以下である。

```text
profile = PositionOnly4Theta
scene = Assets/Scenes/Experiment2_ToH_3Theta/Experiment2_ToH_4Theta_PositionOnly.unity
W = 10 mm
theta = 25°, 45°, 65°, 85°
method = Position only
tracks = 4 theta × 1 method × 2 starts = 8 tracks
d range = 0..48 mm
LowStart = 0 mm
HighStart = 24 mm
step = 4 -> 2 -> 1 mm
Practice = 3 trials
main flow = TrialReady -> Countdown -> MovementGuide -> HapticFocus -> Response
```

削除または無効化された主な要素は以下である。

```text
Strength Method:
  現行の本実験条件から除外する。

theta 30°, 60°, 90°:
  現行の本実験条件では使わない。

Practice 4:
  Strength practice は現行Practiceから除外する。

Practice中のProgress:
  表示しない。Practice x / 3 のみ表示する。

PositionOnly4Thetaでの自動Break:
  Break UIとResume機構はコードに残るが、現行profileでは自動Breakに入らない。
```

## 3. 本実験条件

### 3.1 刺激幅

刺激幅 `W` は固定する。

```text
W = 10 mm
a = W / 2 = 5 mm
```

### 3.2 theta条件

現行の本実験では、以下の4条件を用いる。

| conditionId | method | theta [deg] | theta [rad] |
| ----------: | :----- | ----------: | ----------: |
| 1 | Position | 25 | 0.4363323130 |
| 2 | Position | 45 | 0.7853981634 |
| 3 | Position | 65 | 1.1344640138 |
| 4 | Position | 85 | 1.4835298642 |

### 3.3 Method条件

現行の本実験では `Position Method` のみを用いる。

```text
method:
  Position only
```

`Strength Method` は旧計画および旧sceneには残っているが、`PositionOnly4Theta` の本実験条件・randomization・practiceからは除外する。

## 4. 幾何定義

2つの凸面はx軸上に左右対称に配置する。2凸面中心間距離を `d` とする。

```text
leftCenterX  = -d / 2
rightCenterX = +d / 2
```

W と theta から派生する幾何量は以下で計算する。

```text
a = W / 2
r_c = a / sin(theta)
h = a * tan(theta / 2)
kappa = 1 / r_c
```

現行条件での派生値は以下である。

| theta [deg] | radius r_c [mm] | height h [mm] | curvature kappa [1/mm] |
| ----------: | --------------: | ------------: | ---------------------: |
| 25 | 11.83 | 1.11 | 0.0845 |
| 45 | 7.07 | 2.07 | 0.1414 |
| 65 | 5.52 | 3.19 | 0.1813 |
| 85 | 5.02 | 4.58 | 0.1992 |

仮想指半径および現行sceneの主要幾何パラメータは以下である。

```text
fingerRadiusM = 0.0078 m
gapM = -0.006 m
planeYZ.y = 0.21115
planeYZ.z = 0
distanceMaxMm = 48
virtual finger color = #E9CB87
```

## 5. Position Method

指中心位置を `x_f`、凸面中心を `x_c` とし、凸面中心から見た指の局所位置を以下で定義する。

```text
localFingerX = x_f - x_c
```

仮想接触位置は以下で求める。

```text
x_s = alpha * localFingerX
alpha = a / (a + r_f * sin(theta))
```

Position Method では、この仮想接触位置に基づいて超音波焦点位置そのものを移動する。

```text
x_p_local = x_s
x_p = x_c + x_s
```

現行実験では、Strength Method のように焦点を指中央に固定して強度だけを変える条件は使わない。

## 6. Staircase

### 6.1 基本方針

距離 `d` は 1-up 1-down staircase で更新する。

```text
response = One:
  d を増やす

response = Two:
  d を減らす
```

回答と更新方向の対応は、参加者が「1つ」と感じる距離では2つの凸面が近すぎるため距離を増やし、「2つ」と感じる距離では距離を減らす、という解釈に基づく。

### 6.2 Tracks

各theta条件にLowStartとHighStartの2本のtrackを用いる。

```text
4 theta × 2 starts = 8 tracks
```

track mapping は以下である。

| trackOrderId | conditionId | method | theta [deg] | startType |
| -----------: | ----------: | :----- | ----------: | :-------- |
| 1 | 1 | Position | 25 | LowStart |
| 2 | 1 | Position | 25 | HighStart |
| 3 | 2 | Position | 45 | LowStart |
| 4 | 2 | Position | 45 | HighStart |
| 5 | 3 | Position | 65 | LowStart |
| 6 | 3 | Position | 65 | HighStart |
| 7 | 4 | Position | 85 | LowStart |
| 8 | 4 | Position | 85 | HighStart |

### 6.3 距離範囲と開始距離

現行profileの距離範囲は以下である。

```text
d_min = 0 mm
d_max = 48 mm
```

開始距離は以下である。

```text
LowStart = 0 mm
HighStart = 24 mm
```

旧3-theta計画の `d_max = 64 mm`、Position `LowStart = 4 mm`、Position `HighStart = 28 mm`、Strength `LowStart = 8 mm`、Strength `HighStart = 48 mm` は、現行の `PositionOnly4Theta` では使わない。

### 6.4 Step schedule

現行profileのstep scheduleは以下である。

```text
stepScheduleType = Position_4_2_1_Dmax48
```

具体的には以下である。

```text
reversalCount = 0:
  step = 4 mm

reversalCount = 1:
  step = 2 mm

reversalCount >= 2:
  step = 1 mm
```

### 6.5 Reversalと閾値

reversalは、距離更新方向が前回と変わったときに発生する。

```text
Increase -> Decrease
Decrease -> Increase
```

各trackは5回のreversalに到達した時点で正常終了する。

```text
targetReversals = 5
```

track閾値は、3回目、4回目、5回目のreversal distanceの平均として定義する。

```text
trackThreshold = mean(reversal 3, reversal 4, reversal 5)
```

### 6.6 端点打ち切り

端点で逆向き回答が2回確認された場合、そのtrackはcensoredとして終了する。

```text
CensoredLow:
  d = 0 mm で Two が2回

CensoredHigh:
  d = 48 mm で One が2回
```

censored track は正常な `trackThreshold` を持たないため、主解析では別扱いにする。

## 7. Randomization

現行randomization CSVは以下に配置する。

```text
Assets/StreamingAssets/Experiment2_ToH_4Theta_PositionOnly/randomization_master.csv
```

生成条件は以下である。

```text
participants = P001..P040
rows per participant = 8
total data rows = 320
stageIndex = 0
method = Position only
```

CSV列は以下である。

```text
participantId
randomSeed
stageIndex
stageOrderIndex
trackOrderId
conditionId
method
thetaMaxDeg
thetaMaxRad
startType
stimulusWidthMm
lowStartMm
highStartMm
dMinMm
dMaxMm
stepScheduleType
```

participant内のorder制約は以下である。

```text
1. 8 trackをすべて1回ずつ含む。
2. 隣接trialで同じthetaを続けない。
3. 前半4 trackにLowStart 2本、HighStart 2本を含める。
4. 後半4 trackにLowStart 2本、HighStart 2本を含める。
5. LowStart / HighStart が3連続以上にならない。
6. 4-theta windowが単調増加または単調減少にならない。
7. 40名全体でtheta位置、start位置、half-thetaの偏りを小さくする。
```

実装では、participantごとに8-rowのorderを持ち、既存の5-stage reversal進行の中でそのorderを再利用する。CSVは全trial列挙ではなく、stage内でtrackを選ぶ優先順を定義する。

## 8. Trial flow

現行の本実験trialは以下の5フェーズで構成する。

```text
TrialReady
Countdown
MovementGuide
HapticFocus
Response
```

### 8.1 TrialReady

TrialReadyでは刺激を出さない。

```text
haptics = OFF
participant text = Press [S] to begin.
```

### 8.2 Countdown

Countdownは2秒で、赤いcountdown ringを表示する。旧文言の `Get ready` と `The guide will start soon.` は表示しない。

```text
countdownSec = 2.0
haptics = OFF
```

### 8.3 MovementGuide

MovementGuideでは、指速度制御のためのバー、赤いguide circle、virtual fingerを表示する。旧文言の `Follow the guide` と `Trace the red circle with your finger.` は表示しない。

```text
haptics = OFF
guideHalfRangeMm = 35.0
guideSpeedMmPerSec = 40.0
guideRoundTrips = 1.5
endpointPauseSec = 0.1
guideCircleRadiusMm = 4.0
guideFingerRadiusM = 0.0078
guideGapM = -0.006
guideCenterYNormalized = 0.52
```

guide移動時間の目安は、片側35 mm、往復70 mm、1.5往復で約105 mm移動するため、40 mm/sでは約2.6秒である。endpoint pauseを含めると約2.9秒程度になる。

### 8.4 HapticFocus

HapticFocusでは、触覚を出しながら参加者が動き続けて数を判断する。

```text
hapticFocusSec = 5.0
haptics = ON
participant text = Keep moving and decide the number.
```

Practice 2 / 3 ではHapticFocus文言だけを後述のpractice専用文言に差し替える。

### 8.5 Response

Responseでは触覚を継続し、参加者が回答を選択してEnterで確定する。

```text
haptics = ON
```

本実験Responseの表示文言は以下である。

```text
If it feels like one, press [1].
If it feels like two, press [2].

Selected: -
```

`Press [Enter] to confirm.` は、`[1]` または `[2]` が選択された後にのみ表示する。

## 9. 触覚ON/OFF仕様

現行の本実験では、触覚は以下のフェーズでのみONにする。

| phase | haptics |
| :---- | :------ |
| TrialReady | OFF |
| Countdown | OFF |
| MovementGuide | OFF |
| HapticFocus | ON |
| Response | ON |

例外として、Practice 1の説明フェーズでは触覚をONにする。これは「映像と連動した触覚を感じるか確認する」目的のためである。

## 10. Practice

Practiceは3 trialで構成する。本番staircaseは進めない。

Practice中はProgressを表示しない。画面上部には `Practice x / 3` を表示する。

### 10.1 Practice 1

Practice 1 は特殊な2フェーズ構成である。

```text
PracticeInstruction
Response
```

Practice 1 条件は以下である。

```text
method = Position
W = 10 mm
theta = 85°
distance = 24 mm
expected = Two
```

PracticeInstructionでは、旧2画面運用で左側に出していたvirtual finger、平面、凸面の映像を、1画面運用として中央上側に表示する。下側には以下の説明を表示する。

```text
In this experiment, you will report the number of convex surfaces you feel.

Please confirm that you can feel tactile feedback linked with the visual display.

Press [S] to answer.
```

Practice 1 の説明フェーズでは、通常のTrialReadyとは異なり触覚をONにする。

```text
haptics = ON
```

Practice 1で映像が見えなかった問題は、camera culling maskが主因ではなく、ScreenSpaceOverlayの白背景UIがvirtual camera出力を覆っていたことが原因と判断された。現行実装では、Practice 1のsingle visual状態でその背景被りを避ける。

`[S]` を押すと、Countdown / MovementGuide / HapticFocus を通らずにResponseへ進む。

### 10.2 Practice 2

Practice 2 は本番と同じ5フェーズ構成である。

```text
TrialReady
Countdown
MovementGuide
HapticFocus
Response
```

Practice 2 条件は以下である。

```text
method = Position
W = 10 mm
theta = 85°
distance = 0 mm
expected = One
```

TrialReadyでは以下を表示する。

```text
In the actual trials, the visual display you just saw will not be shown.

Instead, you will use the finger-speed guide.

Press [S] to continue.
```

HapticFocusでは、本番文言の代わりに以下を表示する。

```text
Keep moving. In some trials, the convex surfaces may overlap completely.
```

### 10.3 Practice 3

Practice 3 も本番と同じ5フェーズ構成である。

```text
TrialReady
Countdown
MovementGuide
HapticFocus
Response
```

Practice 3 条件は以下である。

```text
method = Position
W = 10 mm
theta = 85°
distance = 9 mm
expected = ambiguous / depends on perception
```

TrialReadyでは以下を表示する。

```text
Let's practice one more time.

Press [S] to continue.
```

HapticFocusでは、本番文言の代わりに以下を表示する。

```text
Keep moving. In some trials, the convex surfaces may overlap slightly.
```

### 10.4 Practice Response

PracticeのResponseでは、本番より丁寧な説明を表示する。

画面上部には以下を表示する。

```text
Practice x / 3

Please report the number of convex surfaces you perceived.
```

本文側には以下を表示する。

```text
If you felt one convex surface, press [1].
If you felt two convex surfaces, press [2].

Selected: -
```

`Press [Enter] to confirm.` は `[1]` または `[2]` が選択された後にのみ表示する。

## 11. Registration / Headphone / Main instruction

### 11.1 Registration

Registrationではparticipant IDを入力する。以降のmain randomizationはparticipant IDに対応するCSV行から読み込む。

### 11.2 Headphone instruction

Practice終了後にはHeadphone instructionを表示する。Practiceで見ていた凸面・指visualizationは本番では表示されない。

### 11.3 Main experiment instruction

Main experiment instructionでは、正確なtrial数を示さず、progress barはおおまかな進捗であることを説明する。

```text
The exact number of trials is not shown.
The progress bar shows the approximate progress.

For each trial, move your finger left and right about 3 strokes.

Please do not spend too long deciding.
If you are unsure, choose the answer that feels closer.
```

## 12. Progress表示

Practice中はProgressを表示しない。

本実験中は、8 tracks × 5 reversals = 40 unitsを基準にしたapproximate progressを表示する。

```text
totalProgressUnits = activeTrackCount × targetReversals
                   = 8 × 5
                   = 40
```

各trackの進捗は、完了reversal数に、現在のreversal segment内のtrial数から推定したpartial progressを加えた近似値として扱う。

FinishedまたはCensoredになったtrackは、Progress上はtargetReversals到達相当として扱う。

このProgressは参加者向けの近似表示であり、正確な残りtrial数や残り時間を意味しない。

## 13. Break / Resume / Undo

### 13.1 Break

Break UIとBreak rowの仕組みはコードに残っているが、現行の `PositionOnly4Theta` profileでは自動Breakに入らない。

実装上、Stage 0 / Stage 2 後のBreak判定は `ThreeThetaMethodSpecific` profileに限定されている。そのため、現行4-theta Position-only実験で途中休憩を入れる必要がある場合は、実験者が別途運用で休憩を入れるか、Break条件を明示的に変更する必要がある。

### 13.2 Resume

Resume snapshot機構は、`PositionOnly4Theta` でもmethod-specific runtime profileとして扱われるため利用対象に含まれる。

```text
enableResumeFromSnapshot = true
resumeSnapshotPath = .resume.json のフルパス
```

Resume成功時には、ResumeConfirmation画面を表示し、Spaceで再開する。

```text
Resume detected

Please wait for the experimenter.

Press [Space] to resume.
```

Resume後は新しいruntime CSVを作成し、最初にResume marker rowを保存する。

### 13.3 Undo

Undoは実験者操作として残す。

```text
Backspace / U:
  Undo last confirmed trial
```

Undoは、Enter確定直前のsnapshotへ復元する方式である。過去のCSV行は削除せず、`rowType = Undo` のrowを追記する。解析時にはUndo rowを見て、Undo対象のTrial rowを除外する。

現行コードでは、Undo eligible stateは主に `TrialReady`、`StimulusActive`、`Finished` であり、Countdown / MovementGuide / HapticFocus / Response の未確定guide状態は、別の未確定trial cancel処理として扱われる。

## 14. CSV logging

Runtime出力先は現行scene設定で以下を使う。

```text
_outputs/experiment2_toh_4theta_position_only
```

CSVには、participant、session、practice/main区分、trial phase、track、condition、response、staircase状態、randomization状態、AUTD診断値などを保存する。

現行profileで重要な列は以下である。

```text
participantId
sessionId
randomSeed
practiceMode
trialPhase
rowType
globalTrialIndex
currentStage
stageOrderIndex
trackOrderId
conditionId
method
stimulusWidthMm
thetaMaxDeg
thetaMaxRad
startType
lowStartMm
highStartMm
dMinMm
dMaxMm
distanceBeforeResponseMm
distanceAfterResponseMm
currentStepMm
stepScheduleType
response
responseCode
selectedResponseBeforeConfirm
responseSelectedAt
responseConfirmedAt
isReversal
reversalCount
reversalDistancesSoFar
trackState
finishReason
trackThresholdMm
guideEnabled
countdownSec
guideHalfRangeMm
guideSpeedMmPerSec
guideRoundTrips
endpointPauseSec
hapticFocusSec
movementGuideStartedAt
movementGuideEndedAt
hapticFocusStartedAt
hapticFocusEndedAt
responseStartedAt
fingerRadiusMm
gapMm
planeY
planeZ
actualLoopRate
actualEnqueueRate
effectiveLmFrequencyHz
queuedFocusSends
faultedFocusSends
stimulusActive
```

Practice rowでは、practiceIndexとpracticeExpectedResponseも保存する。

## 15. AUTD送信仕様

現行の触覚送信方式は、既存のNoAwait系実装を維持する。

```text
sendMode = NoAwaitFireAndForget
noAwaitBackend = LatestOnlySingleSender
Frequency = 5 Hz
PointsPerCycle = 100
requestedPointRate = 500 points/s
thetaMode = SampleIndex
dropFocusSendsWhenInactive = true
```

ここでの `500 points/s` は、要求・enqueueされる点列の目標レートであり、論文上では `500 Hz physical update` と断言しない。実機・通信状態を含む実効値は、CSVおよびdebug表示の以下で確認する。

```text
actualLoopRate
actualEnqueueRate
effectiveLmFrequencyHz
queuedFocusSends
faultedFocusSends
stimulusActive
```

## 16. 解析計画

### 16.1 主従属変数

```text
two-convex discrimination threshold [mm]
```

### 16.2 Track threshold

各trackの閾値は以下で求める。

```text
trackThreshold = mean(reversal 3, reversal 4, reversal 5)
```

### 16.3 Condition threshold

各theta条件にはLowStartとHighStartの2本があるため、両方が正常終了した場合は以下でcondition thresholdを求める。

```text
conditionThreshold = mean(LowStart threshold, HighStart threshold)
```

片方または両方がcensoredになった場合は、主解析に入れるかどうかを事前に決める。基本方針としては、主解析では両startが正常終了したconditionを用い、censored結果は発生率と方向を別途報告する。

### 16.4 主解析

現行実験ではMethod要因がないため、旧計画の `Method × Theta` 解析は行わない。

主解析はThetaのみの参加者内要因として扱う。

```text
thresholdMm ~ Theta

Theta:
  25°, 45°, 65°, 85°
```

候補は以下である。

```text
1. 1要因反復測定ANOVA
2. 欠損やcensoringがある場合の補助的線形混合モデル

thresholdMm ~ Theta + (1 | Participant)
```

補助解析として以下を確認する。

```text
LowStart / HighStart差
CensoredLow / CensoredHigh発生率
reversal trajectory
response time
actualEnqueueRate / effectiveLmFrequencyHz
Practice response
Resume / Undoの有無
```

## 17. 図示計画

主図は以下とする。

```text
x-axis:
  theta_max

y-axis:
  two-convex discrimination threshold [mm]

points / line:
  Position Method only
```

補助図として以下を検討する。

```text
LowStart / HighStart別threshold
censoring rate by theta
participant-level threshold lines
reversal trajectories
response time by phase / theta
AUTD actualEnqueueRate / effectiveLmFrequencyHz
```

## 18. 被験者への説明要点

説明内容は、現行のPosition-only設計に合わせて以下を中心にする。

```text
この実験では、空中超音波によって指先に凸面のような触覚刺激を提示します。

あなたには、感じた凸面の数が1つか2つかを回答してもらいます。

Practice 1では、映像と連動した触覚を確認します。

本番trialでは、先ほどのような凸面と指の映像は表示されません。

本番trialでは、画面上のfinger-speed guideに合わせて指を動かしてください。

刺激が1つに感じた場合は [1]、2つに感じた場合は [2] を押してください。

選択後、[Enter] を押して回答を確定してください。

迷った場合も、より近いと感じた方を選んでください。
```

## 19. 実験時間の見積もり

本実験のtrack数は以下である。

```text
8 tracks
```

各trackが5 reversalで終了するため、想定trial数はおおよそ以下である。

```text
8 tracks × 10..16 trials
= 約80..128 main trials
```

1 trialには以下が含まれる。

```text
Countdown:
  2.0 s

MovementGuide:
  約2.6..2.9 s

HapticFocus:
  5.0 s

Response:
  participant dependent
```

そのため、1 trialあたりは回答時間を含めておおよそ10..16秒程度を見込む。main experiment全体では、おおよそ15..35分程度を想定する。Practice、説明、ヘッドフォン調整、休憩運用、Resume対応を含めると、全体では30..50分程度を見込む。

## 20. まとめ

現行Experiment 2の最終仕様は以下である。

```text
profile:
  PositionOnly4Theta

scene:
  Assets/Scenes/Experiment2_ToH_3Theta/Experiment2_ToH_4Theta_PositionOnly.unity

W:
  10 mm

theta:
  25°, 45°, 65°, 85°

method:
  Position only

tracks:
  4 theta × 2 starts = 8 tracks

distance:
  d_min = 0 mm
  d_max = 48 mm

starts:
  LowStart = 0 mm
  HighStart = 24 mm

step:
  4 -> 2 -> 1 mm

targetReversals:
  5

threshold:
  mean of reversals 3, 4, 5

main flow:
  TrialReady -> Countdown -> MovementGuide -> HapticFocus -> Response

haptics:
  ON only in HapticFocus and Response
  exception: Practice 1 explanation is ON

Practice:
  3 trials
  theta = 85°
  distance = 24, 0, 9 mm

Progress:
  hidden during Practice
  approximate 40-unit progress during main

Break:
  not automatically entered in PositionOnly4Theta

Resume / Undo:
  retained as runtime operation support
```

この設計により、旧計画のPosition/Strength比較ではなく、Position Methodに限定した4段階theta条件で、2凸面の空間分解能をより集中的に測定する。
