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

`local-app.json` は実行ファイルと同じ配布フォルダーに置きます。ローカルリーグ対局、GTP プロトコル確認、SGF 保存場所報告にも対応しています。外部画面では中国ルールの盤サイズとコミを設定し、既存の対局ウィンドウおよび終局後の評価値レビューを利用します。大会ルール編集、SGF 入力と盤面編集、CGOS、ポン抜きの既存画面は引き続き互換ソース側で利用できます。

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
