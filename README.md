# Oasis Go

Game Oasis 向けの囲碁プレイルーム、対局ルール、SGF・GTP アダプター、CGOS コネクター。

## 開発

.NET SDK は global.json を参照してください。共通ライブラリーは [Game Oasis (KifuwarabeGo2026)](https://github.com/muzudho/KifuwarabeGo2026) にあります。
Game Oasis のサブモジュールとしてチェックアウトするか、両リポジトリーを同じ親フォルダーに配置してください。GameOasisRoot で共通リポジトリーの場所も指定できます。

    dotnet build OasisGo.slnx -c Release "-p:OasisGoRoot=$($PWD.Path)/"

Game Oasis のロビーから同梱の囲碁機能を利用できます。既存のアセンブリ名・プロトコルを維持しています。

## 外部ローカルアプリ

`OasisGo.LocalMatch` は、将棋・連珠・チェスと同じローカルアプリ登録方式を利用する独立した囲碁対局の実行ファイルです。Game Oasis を起動せずに黒白を操作することもできます。Game Oasis から起動した場合は登録済みのエントリーとそのエンジンオプションを受け取ります。

    dotnet publish OasisGo.LocalMatch/OasisGo.LocalMatch.csproj -c Release -o artifacts/local-match
    dotnet artifacts/local-match/OasisGo.LocalMatch.dll --register-with-game-oasis

`local-app.json` は実行ファイルと同じ配布フォルダーに置きます。ローカルリーグ対局、GTP プロトコル確認、SGF 保存場所報告にも対応しています。外部画面では共通の大会ルール編集、盤面編集（黒白の配置、消去、手番、取り消しとやり直し）、対局ウィンドウおよび終局後の評価値レビューを利用できます。対局ホストは中国ルールに対応しています。コンピューターと編集局面から対局する際は、エンジン側で初期局面を設定できたことを既存の初期局面設定処理で確認します。

外部ローカル対局設定の `KIFU REVIEW` または `OasisGo.LocalMatch --review <sgf-file>` から、既存 SGF を独立した盤面・評価値ビューで開けます。左右・上下・PageUp・PageDown・Home・End キーで移動し、Close で設定画面へ戻れます。保存済みのレビュー起動要求も外部 Windows ホストで受け付けます。盤面再生は旧ロビーと共通の `GoRecordReplay` が担当します。コメント編集や変化図編集は従来の互換レビュー画面で利用できます。

大会ルールの保存先は Game Oasis データフォルダー内の `OasisGo/tournament-rules.local.json` です。初回に旧 `application-settings.json` の大会ルール一覧を読み取り、外部アプリと旧ロビー画面で同じ一覧を使います。

CGOS の接続先は `OasisGo/cgos-connections.local.json`、囲碁の棋譜保存フォルダーと自動保存設定は `OasisGo/record-preferences.local.json` に保存します。いずれも初回のみ旧共有設定から引き継ぎます。接続先の ID、接続先の Wi-Fi 設定、および既存棋譜の保存先はそのまま利用できます。

CGOS の同梱登録情報・接続先設定・棋譜保存の判断は `OasisGo.Connectors.Cgos.Application` が所有します。観戦を開くとコネクターが `CgosWatchSnapshot` を独立した囲碁ウィンドウへ渡し、対局中の着手・評価値・持ち時間・終局結果を更新します。Close は観戦ウィンドウだけを閉じます。人間が着手する CGOS 対局は従来の入力画面を利用し、外部観戦ホストが利用できない場合にも従来画面へ戻ります。

ポン抜きの App Provider 通信、設定の取得と評価、着手通知の進行、および囲碁の棋譜保存処理は `KifuwarabeGo2026.Reference.MatchRunner.Go` が所有します。Game Oasis のポン抜き設定から対局を開始すると、独立した囲碁ホストがプロバイダーの初期局面を読み、黒白の対局者・着手通知・終局判定を管理します。プロバイダーと対局者の選択画面は互換ソース側で利用できます。

## 公開仕様とテストデータ

- [Go Apps 実装リファレンス](PublicDocs/GoApps/README.md)
- [GTP 原子的指定局面仕様](docs/Dev/CurrentState/AtomicPositionProtocol.md)
- [SGF 解析情報形式](docs/Dev/CurrentState/SgfAnalysisFormat.md)
- [GTP・CGOS・SGF 回帰ベクトル](Conformance/FormalAdapters/v1/README.md)
- [Game Oasis プレイルーム・ローカルリーグ登録仕様](https://github.com/muzudho/KifuwarabeGo2026/blob/master/docs/Dev/CurrentState/LocalApplications.md)

## ローカル対局設定画面

[`LocalMatchScreen`](KifuwarabeGo2026.Reference.PlayRoomGui.Go.MonoGame/LocalMatch/LocalMatchScreen.cs) は、大会選択、対局ルール、プレイヤー選択、ランダムシード、棋譜入力、対局開始を配置する MonoGame の画面です。ホストから `LocalMatchSetupView` を受け取り、対局開始や棋譜、シードなどのクリック操作を `LocalMatchSetupAction` として返します。

プレイヤー選択とハンドル入力には Game Oasis の `PlayerSelectorRenderer` を使用しています。他競技の対局設定でも同じ共通部品を利用できます。

## Game Oasis ロビーとの接続

大会ルール、盤面編集、棋譜レビュー、CGOS、ポン抜き、GTP の既存ロビー画面は [互換ソース](Compatibility/README.md) として OasisGo で管理しています。共有 UI 部品は Game Oasis を利用します。

ロビーでのCGOS接続設定の読み書き、観戦画面の入力・描画、囲碁の盤面投影と旧エンジン参加設定形式もこの互換ソースが所有します。ローカルリーグのGTPプロトコル確認は囲碁プレイルームホストの確認コマンドが担当します。
