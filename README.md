# Oasis Go

Game Oasis 向けの囲碁プレイルーム、対局ルール、SGF・GTP アダプター、CGOS コネクター。

## 開発

.NET SDK は global.json を参照してください。共通ライブラリーは [Game Oasis (KifuwarabeGo2026)](https://github.com/muzudho/KifuwarabeGo2026) にあります。
Game Oasis のサブモジュールとしてチェックアウトするか、両リポジトリーを同じ親フォルダーに配置してください。GameOasisRoot で共通リポジトリーの場所も指定できます。

    dotnet build OasisGo.slnx -c Release "-p:OasisGoRoot=$($PWD.Path)/"

Game Oasis のロビーから同梱の囲碁機能を利用できます。既存のアセンブリ名・プロトコルを維持しています。
