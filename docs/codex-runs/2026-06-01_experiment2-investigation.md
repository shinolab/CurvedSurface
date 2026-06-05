# Experiment2 Investigation Before New ToH Scene

Date: 2026-06-01

## Scope

新しいToH向けExperiment2シーンを作成する前の静的調査のみを行った。コード、scene、prefabは変更していない。

調査対象:

- `Assets/Scenes/2Curves/WTheta/2Curves_WTheta.unity`
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1_OneCurveCurvature.unity`
- `Assets/Scenes/Experiment2/Experiment2_TwoConvexSpatialResolution.unity`

## Edited files

- `docs/codex-runs/2026-06-01_experiment2-investigation.md`

## Reason for each change

- 指定された調査結果をCodex run reportとして保存するため。既存のC#、Unity scene、prefab、meta、ProjectSettings、Packagesは編集していない。

## New Experiment2で流用すべき既存スクリプト・scene・GameObject

### ベースscene / GameObject

新規sceneのベースは、旧Experiment2ではなく `Assets/Scenes/2Curves/WTheta/2Curves_WTheta.unity` を複製するのがよい。

流用すべきGameObject構成:

- `AUTD3Controller`
  - 12個の `AUTD3` child device prefab配置を保持する。
  - TwinCAT link typeは触らない。
  - `Focus` visualizer参照も保持できる。
- `Manager`
  - W/theta geometryの中心になるため、新Experiment2用Manager componentに差し替えて使う。
- `CurveController`
  - 2凸面W/thetaの視覚曲面。最近の修正で `Distance < W` 時の左右曲面の重なりを中央でclipする実装になっている。
- `PlaneController`
  - `Distance` と `W` に応じて左右外側と中央平面を生成する実装が新Experiment2にも合う。
- `FingerController`
  - W/theta凸面接触位置と `FingerVirtual` renderer center alignmentの修正済み実装をベースにする。
- `CameraVirtual`, `CameraReal`
  - Experiment1の `SceneLayoutController` パターンで、被験者用/実験者用表示を切り替える。
- `Canvas`, `TextRadius`, `TextDepth`, `TextMethod`
  - 新Experiment2ではlegacy UIとして基本非表示にし、Runtime Canvas側で画面を構成するのがよい。
  - ただし初期配線確認やdebug用参照としては残せる。

### 2Curves WThetaから流用すべきコード

- `Assets/Scenes/2Curves/WTheta/Manager2C2D_WTheta.cs`
  - W/theta derived geometryの式を流用する。
  - `W`, `theta_max`, `Distance`, `CurveRadius`, `CurveHeightDepth`, `alpha(Delay)`, `ActualFingerTravelWidth` の算出が新Experiment2の触覚条件の基礎になる。
  - 新Experiment2では実験中のキー操作で条件が変わらないよう、`Update()` の `0` / arrow / `A,D` debug操作は入れないか、実験者debug専用に隔離する。
- `Assets/Scenes/2Curves/WTheta/AUTDController2C2D_WTheta.cs`
  - 2凸面で現在のfinger Xから左右どちらの曲面を選ぶか、`curveCenterX = +/- Distance/2` とする処理を流用する。
  - Position method: surface/contact位置にfocusを置き、`amp=1`。
  - Strength method: finger直下にfocusを置き、`P = 1 - abs(phi)/thetaMax`, `amp=sqrt(P)`。
  - `NoAwaitFireAndForget`, `Frequency=5`, `PointsPerCycle=100`, `LMRadius=0.003`, `SampleIndex`, `SpatialUniform`, `resendStaticEveryLoop=false` のNoAwait500Hz設定を流用する。
  - ただし現状のWTheta controllerは常時geometryがactiveなら送信するため、新Experiment2用には `SetStimulusActive(bool)` とinactive時の `Static(0)` を必ず追加する。
- `Assets/Scenes/2Curves/WTheta/CurveController2C2D_WTheta.cs`
  - `Distance < W` 時の左右曲面clip済み実装を流用する。
- `Assets/Scenes/2Curves/WTheta/PlaneController2C2D_WTheta.cs`
  - W/thetaの `HalfStimulusWidth` と `Distance` から平面meshを作る実装を流用する。
- `Assets/Scenes/2Curves/WTheta/FingerController2C2D_WTheta.cs`
  - W/theta接触点 + 法線ベースのvirtual finger表示と、renderer center alignmentを流用する。

### Experiment1から流用すべきコード

- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1TrialManager.cs`
  - `ParticipantRegistration -> Practice1 -> Practice2 -> HeadphoneInstruction -> MainExperimentReady -> TrialReady -> StimulusActive -> InterTrial/Rest -> Finished` の流れが、新Experiment2の土台として有用。
  - Practice中はCSV保存せず、本実験開始時に `logger.Open(participantId, sessionId)` する設計を流用する。
  - `startTrialIndex` と `isRetakeSession` の考え方も再開実験に有用。
  - `Escape` abort時のAUTD OFFとCSV保存方針も参考になる。
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1UIController.cs`
  - participant number入力から `P001` 形式を作る実装を流用する。
  - `sessionId = S001` 固定、start trial入力、registration error表示が使える。
  - `T` でParticipant/Experimenter viewを切り替える設計が現行Experiment1と揃う。
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1SceneLayoutController.cs`
  - legacy Canvas非表示、被験者画面と実験者画面のcamera rect切替が有用。
  - Experiment1型に依存するので、そのまま使うのではなく新Experiment2型へコピーして調整する。
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1Logger.cs`
  - project rootから `_outputs/...` へUTF-8 CSVを書き、filenameをparticipant/session/timestampで作る実装を流用する。
  - 新Experiment2ではCSV schemaは新規に作る。
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1RandomizationLoader.cs`
  - StreamingAssets上のmaster CSVを厳密に検証し、失敗時にrandom fallbackしない方針を流用する。
- `Assets/Scenes/Experiment1_OneCurveCurvature/Experiment1Condition.cs`
  - W/theta式 `a=W/2`, `r_c=a/sin(theta_max)`, `h=a*tan(theta_max/2)` は新Experiment2でも使う。

## 流用しない方がよい旧Experiment2要素

旧Experiment2 (`Assets/Scenes/Experiment2/`) は、今回の新Experiment2では基本的にベースにしない方がよい。

流用しない方がよいもの:

- `Assets/Scenes/Experiment2/Experiment2_TwoConvexSpatialResolution.unity`
  - scene自体はradius/height設計の旧Experiment2用で、W/thetaベースではない。
  - participant registration、Practice flow、Experiment1型のmain experiment導入、master CSV loaderがない。
  - 新Experiment2のベースにすると、旧プロトコルのserialized値やUIが混ざるリスクが高い。
- `Experiment2Manager2C2D.cs`
  - `radiusMm` / `heightMm` から `HalfCurveLength = sqrt(2rh - h^2)` を作る旧geometry。
  - W/thetaの `W` / `theta_max` / `alpha` とは意味が違うため混用しない。
- `CurveController2C2D_Experiment2.cs`, `PlaneController2C2D_Experiment2.cs`, `FingerController2C2D_Experiment2.cs`
  - 旧radius/height geometry用。最近のWTheta側の曲面clipやFingerVirtual alignment修正を含まない。
- `AUTDController2C2D_Experiment2.cs`
  - NoAwait500Hzやinactive gating、stale send dropの考え方は参考になる。
  - ただしhaptic geometryはradius/height旧式で、W/thetaの `DArc`, `DLat`, `ActualFingerTravelWidth`, `localSurfaceX` ベースではないため、そのまま使わない。
- `Experiment2TrialManager.cs`
  - 旧ToH MinimalValidation / spatial resolution用の `OneUpOneDownStaircase` と `AscendingUntilTwo` に強く結びついている。
  - Start時にloggerを開いて即trialへ入るため、Experiment1型のregistration/practice/main flowとは合わない。
  - participantId/sessionIdはInspector値で、入力UIがない。
- `Experiment2Condition.cs`
  - condition schemaが `radiusMm`, `heightMm`, `startDistanceMm`, `Protocol` 中心。
  - 新Experiment2がW/theta条件なら、新しいcondition modelを作るべき。
- `Experiment2Logger.cs`
  - separate trial/summary CSVやAUTD snapshot列は参考になる。
  - ただしthreshold/reversal列は旧階段法専用なので、新Experiment2のCSVにそのまま持ち込まない。
- `Experiment2UIController.cs`
  - participant blind UI、黒文字/白背景、実験者debug panelは参考になる。
  - registration、practice、startTrialIndex、session flowがないので、そのまま流用しない。

## 新規作成すべきスクリプト一覧

推奨フォルダ:

- `Assets/Scenes/Experiment2_ToH/`

推奨スクリプト:

- `Experiment2ToHCondition.cs`
  - `Experiment2ToHMethod`, `Experiment2ToHTrialState`, response enum、time helper、W/theta condition dataを定義する。
  - `W`, `theta_max`, `Distance`, method, practice/main flag, conditionId, trialIndexを明示する。
- `Experiment2ToHConditionTable.cs`
  - 新Experiment2の条件表をコード上で生成/検証する。
  - master CSV方式にするなら、固定表の生成補助として使う。
- `Experiment2ToHRandomizationLoader.cs`
  - Experiment1と同じく `StreamingAssets/Experiment2_ToH/...csv` からparticipant別trial順を読み込む。
  - header、trial count、participantId、seed、条件値をfail-closedで検証する。
- `Experiment2ToHManager2C2D.cs`
  - `Manager2C2D_WTheta` をベースに、`ApplyCondition(...)` 型の実験用APIにする。
  - 実験中に矢印キー等で条件を変えない。
- `AUTDController2C2D_Experiment2ToH.cs`
  - `AUTDController2C2D_WTheta` をベースに、Experiment1/旧Experiment2の `SetStimulusActive(bool)` を追加する。
  - inactive時の `Static(0)`、送信世代によるstale focus drop、trial CSV用runtime snapshot propertyを持たせる。
- `CurveController2C2D_Experiment2ToH.cs`
  - `CurveController2C2D_WTheta` のclip済み2凸面描画を新Manager型に接続する。
- `PlaneController2C2D_Experiment2ToH.cs`
  - `PlaneController2C2D_WTheta` を新Manager型に接続する。
- `FingerController2C2D_Experiment2ToH.cs`
  - `FingerController2C2D_WTheta` のrenderer alignment済み実装を新Manager/AUTD型に接続する。
- `Experiment2ToHTrialManager.cs`
  - Experiment1のregistration/practice/main flowをベースに、新Experiment2のresponse collectionとtrial progressionを実装する。
  - PracticeはCSV保存しない。
  - TrialReady/Rest/Abort/FinishでAUTDを確実にOFFにする。
- `Experiment2ToHUIController.cs`
  - Experiment1のregistration UIとview modeをベースにする。
  - 旧Experiment2のparticipant response textは文言だけ参考にする。
  - Participant viewでは条件値、method、debug、CSV pathを見せない。
- `Experiment2ToHSceneLayoutController.cs`
  - Experiment1のcamera layoutを新Experiment2型へコピーする。
  - participant viewでは本実験中の3D情報を隠し、practice時だけ必要ならpreviewを出す。
- `Experiment2ToHLogger.cs`
  - Experiment1 loggerのsession CSV作成をベースに、新Experiment2の列を設計する。
  - 必須候補: participantId, sessionId, randomSeed, startTrialIndex, isRetakeSession, trialIndex, conditionId, method, W, thetaMaxDeg/Rad, distanceMm, response, status, trialStart/End, responseTimeSec, AUTD rates, requestedPointRate, sendMode, thetaMode, pointSpacingMode, amp/focus snapshot。
- `Experiment2ToHRandomizationGenerator.cs`
  - master CSVを事前生成する場合のみ `Assets/Experiment2/Randomization/` または `Assets/Experiment2_ToH/Randomization/` に追加する。

## 新規scene作成の推奨手順

1. 新規folderとして `Assets/Scenes/Experiment2_ToH/` を作る。
2. `Assets/Scenes/2Curves/WTheta/2Curves_WTheta.unity` を `Assets/Scenes/Experiment2_ToH/Experiment2_ToH.unity` に複製する。
3. WTheta scriptsを新Experiment2用script名で複製し、class名と参照型だけを差し替える。
4. scene内の以下のcomponentを新Experiment2用scriptへ差し替える。
   - `Manager`
   - `AUTD3Controller`
   - `CurveController`
   - `PlaneController`
   - `FingerController`
5. `Manager` GameObjectに以下を追加する。
   - `Experiment2ToHTrialManager`
   - `Experiment2ToHUIController`
   - `Experiment2ToHLogger`
   - `Experiment2ToHSceneLayoutController`
6. `AUTD3Controller` の12 device child、TwinCAT link、device配置、`Focus` visualizerは保持する。
7. `Canvas` とlegacy `Text*` は残すが、本実験UIでは非表示にする。
8. Serialized defaultsを明示する。
   - `Frequency = 5`
   - `PointsPerCycle = 100`
   - `LMRadius = 0.003`
   - `thetaMode = SampleIndex`
   - `pointSpacingMode = SpatialUniform`
   - `sendMode = NoAwaitFireAndForget`
   - `resendStaticEveryLoop = false`
   - `showRuntimeInfo = false`
9. TrialManager側で、registration中、ready中、rest中、inter-trial中、finished/aborted時は `SetStimulusActive(false)` を呼ぶ。
10. master CSV方式にする場合は `Assets/StreamingAssets/Experiment2_ToH/` を作り、Experiment1 loaderと同じfail-closed検証にする。
11. Unityで新sceneを開き、Missing Script、component参照、camera layout、participant/experimenter切替、AUTD OFF/ON境界、CSV出力を確認する。

## リスクと注意点

- WTheta baseの `AUTDController2C2D_WTheta` はtrial stateを知らない。新Experiment2では必ずstimulus gatingを追加しないと、registration/ready中にも条件範囲内で触覚が出る可能性がある。
- WTheta baseの `Manager2C2D_WTheta.Update()` は `0`, arrows, `A/D` でmethod/W/theta/Distanceを変更する。実験条件固定が必要なら、新Managerでは削除または実験者debug限定にする。
- 旧Experiment2のradius/height geometryとW/theta geometryを混ぜない。`HalfCurveLength` の意味が違う。
- `NoAwaitFireAndForget` は既定で `5 Hz * 100 points = 500` focus enqueue attempts/s。`Send` が詰まるとbacklogやstale focusが起き得るため、旧Experiment2/Experiment1のstale send dropとinactive `Static(0)` は新controllerに入れる。
- `resendStaticEveryLoop=false` を維持する。ONにすると毎pointでStaticを投げてsend負荷と触覚ノイズの原因になり得る。
- sceneのscript差し替えはGUID参照ミスでMissing Scriptを作りやすい。新sceneだけで作業し、既存sceneは触らない。
- Participant viewではmethod、Distance、debug、CSV path、randomization情報を見せない。Practiceだけpreviewを許可するならSceneLayoutで明示的に制御する。
- Randomizationは失敗時にfallback randomへ戻さない。Experiment1と同じくエラー表示して開始させない方が安全。
- 現在のworking treeには既存変更と未追跡assetが多数ある。新Experiment2作成時は対象folder以外を触らない。

## Manual verification steps in Unity

この調査タスクではUnity Play Modeは実行していない。新Experiment2作成時は以下を確認する。

1. `Assets/Scenes/Experiment2_ToH/Experiment2_ToH.unity` を開く。
2. Consoleにcompile errorがないことを確認する。
3. HierarchyにMissing Scriptがないことを確認する。
4. `AUTD3Controller` 配下のAUTD3 device数とID順がWTheta baseと一致することを確認する。
5. Registration画面でparticipant numberから `P001` 形式が作られ、start trialが検証されることを確認する。
6. Practice中はCSVが作られず、本実験開始後だけCSVが開かれることを確認する。
7. Participant viewで条件値、method、debug、CSV pathが見えないことを確認する。
8. Experimenter viewでcondition、state、AUTD rates、current CSV pathが見えることを確認する。
9. TrialReady/InterTrial/Rest/Finished/AbortedでAUTD出力がOFFになることを確認する。
10. Active trial中だけ触覚が出ることを確認する。
11. `Distance < W`, `Distance = 0`, `Distance >= W` で曲面visualが破綻しないことを確認する。
12. `FingerVirtual` が曲面上で浮かず、renderer offsetが補正されていることを確認する。
13. CSV列数、header、participant/session/startTrialIndex/randomSeed/condition値/response/AUTD rate列を確認する。
14. 実機でNoAwait500Hz時の触覚ノイズ、queued/dropped send、Static OFFのタイミングを確認する。

## Send-call-rate estimate

WTheta base、Experiment1、旧Experiment2の現行NoAwait500Hz設定はいずれも:

- `Frequency = 5 Hz`
- `PointsPerCycle = 100`
- `requestedPointRate = 500 focus points/s`
- `LMRadius = 0.003 m`
- `thetaMode = SampleIndex`
- `pointSpacingMode = SpatialUniform`
- `resendStaticEveryLoop = false`

新Experiment2でも同じ設定を使う場合、activeかつin-rangeのtrial中は選択された1曲面に対して約 `5 * 100 = 500` focus enqueue attempts/s になる見込み。`Static(255)` はactive出力開始時、`Static(0)` はtrial停止/範囲外/inactive時に限定するのが望ましい。

## Remaining uncertainty

- Unity Editorは起動しておらず、compile、scene deserialize、Missing Script、Play Mode、AUTD/TwinCAT実機挙動は未検証。
- 新Experiment2の正式な条件表、trial数、practice内容、response定義、randomization方式はこの調査だけでは確定していない。
- 旧Experiment2 loggerのsummary CSVが新Experiment2にも必要かは、最終プロトコル次第。
- WTheta baseの最新visual修正は静的に確認したが、実験2としてのparticipant maskingやpractice previewとの見え方は新scene作成後にUnityで確認が必要。
