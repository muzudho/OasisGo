# Oasis Go

Game Oasis 向けの囲碁プレイルーム、対局ルール、SGF・GTP アダプター、CGOS コネクター。

## 開発

.NET SDK は global.json を参照してください。共通ライブラリーは [Game Oasis (KifuwarabeGo2026)](https://github.com/muzudho/KifuwarabeGo2026) にあります。
Game Oasis のサブモジュールとしてチェックアウトするか、両リポジトリーを同じ親フォルダーに配置してください。GameOasisRoot で共通リポジトリーの場所も指定できます。

    dotnet build OasisGo.slnx -c Release "-p:OasisGoRoot=$($PWD.Path)/"

Game Oasis のロビーから同梱の囲碁機能を利用できます。既存のアセンブリ名・プロトコルを維持しています。

## ローカル対局設定画面

[`LocalMatchScreen`](KifuwarabeGo2026.Reference.PlayRoomGui.Go.MonoGame/LocalMatch/LocalMatchScreen.cs) は、大会選択、対局ルール、プレイヤー選択、ランダムシード、棋譜入力、対局開始を配置する MonoGame の画面です。ホストから `LocalMatchSetupView` を受け取り、対局開始や棋譜、シードなどのクリック操作を `LocalMatchSetupAction` として返します。

プレイヤー選択とハンドル入力には Game Oasis の `PlayerSelectorRenderer` を使用しています。他競技の対局設定でも同じ共通部品を利用できます。

## Game Oasis ロビーとの接続

大会ルール、盤面編集、棋譜レビュー、CGOS、ポン抜き、GTP の既存ロビー画面は [互換ソース](Compatibility/README.md) として OasisGo で管理しています。共有 UI 部品は Game Oasis を利用します。
