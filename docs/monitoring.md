# Appの定期点検

試行中は[Appの実績評価](merge-assessment.md)を毎日更新し、日曜に変更種別ごとの累計を共通週報へ渡す。

[ライブラリの共通タスク](https://github.com/sasakura870/Experience2Notion/blob/main/docs/monitoring.md) から実行する。日本時間の毎朝9時に両方を確認し、実行元の会話へまとめて報告する。App側に別の予約は作らない。適用前は両リポジトリの対象PRの版で試行する。

## 当番と確認箇所

[Appの判断基準](autonomous-maintenance.md) と [技術仕様](TECHNICAL_SPECIFICATION.md) を読み、Appのmainと実際にCIで参照したライブラリのSHAを区別する。対象の組み合わせが不明なら互換性は未確認とする。

| 日程 | 比較するもの |
| --- | --- |
| 毎日 | [Functionsランタイム](https://learn.microsoft.com/en-us/azure/azure-functions/functions-versions)、[isolated workerのリリース](https://github.com/Azure/azure-functions-dotnet-worker/releases)、[AppのCI](https://github.com/sasakura870/Experience2Notion_App/actions/workflows/ci.yml)。失敗したステップ、初出SHA、再実行結果を確認。保留中・中止・取得不能を成功に含めない |
| 月曜 | 3つのRunの入力検証・例外処理。書籍の空白ISBN、音楽の候補なしと画像なし、飲食店の住所行数・日付・Base64・検索上限を既存の[単体テスト](../Experience2Notion_App.UnitTests)と照合。ログに本文や検索語を含める経路はファイルと行番号だけ記録 |
| 水曜 | [csproj](../Experience2Notion_App/Experience2Notion_App.csproj) の対象.NET、Functions v4、Worker、Worker.Sdk、HTTP統合、Application Insights、テスト依存を [NuGet](https://www.nuget.org/packages) と照合。リポジトリの指定と実際のデプロイ環境は区別する |
| 金曜 | 重複する検証・変換処理と直接の画像取得、ログの改善を調べる。影響する呼び出し元と変更効果を説明できる候補だけ残す |
| 毎月1日 | [Program.cs](../Experience2Notion_App/Program.cs) のDIと状態共有、Functionとライブラリの責務、認可とショートカットへの影響を整理 |
| 日曜 | 新規・未対応・判断待ち・監視失敗を共通週報に渡す。App単独では投稿しない |

## ライブラリから呼び出し元まで追う

- 書誌と書影 → [CreateBookPageFunction](../Experience2Notion_App/CreateBookPageFunction.cs) の入力、画像のMIME型、独自例外の400変換。
- アルバム候補と画像URL → [CreateMusicAlbumPageFunction](../Experience2Notion_App/CreateMusicAlbumPageFunction.cs) の先頭画像、空配列でのアップロード、例外伝播。
- Braveの応答 → [CreateRestaurantPageFunction](../Experience2Notion_App/CreateRestaurantPageFunction.cs) の店舗判定、0件の文言、店名から住所付きへの切替、最大6回、429時の再検索なし。
- Notionの保存結果 → 全Runの登録引数、日付と画像順、成功時のurl。Runの直接実行だけで実ホストの認可や応答を保証しない。

ライブラリだけで解決する候補はそのIssueに影響先を集約する。App固有の独立した作業だけをAppで起票する。判断が要る変更は相談に回す。共通の実行ID、両SHA、前回との差、公式URLまたは再現結果、対象コード、影響、優先度、期限、既存リンクを返す。取得不能は未確認として前回成功値を保つ。

## 投稿しない試行

架空のWorker更新期限を対象バージョンに適用し、共通手順で初回のApp候補1件、模擬起票後の再実行0件を確認する。非対象版では0件、リリース取得失敗では未確認、429時の再検索追加案では判断待ちとなる。実際の設定・コード・本番データは変更しない。

Phase 3は読み取り・提案が基本で、明示許可時のみ自動Issue起票まで。実装・push・PR作成は禁止。別途許可されたPhase 4への引き継ぎは[隔離実装手順](autonomous-maintenance.md)に従う。
