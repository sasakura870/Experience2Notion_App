# プロジェクト概要

iPhoneショートカット → Azure Functions v4（.NET 10 isolated worker）→ [Experience2Notion](https://github.com/sasakura870/Experience2Notion) → Notion の順で処理する。ショートカットは成功時の url でページを開く。

## 処理の分担

- [Program.cs](../Experience2Notion_App/Program.cs) でASP.NET Core統合、Application Insights、ライブラリのサービスを構成する。サービスはシングルトンなのでリクエストごとの状態を保持させない。
- [Models](../Experience2Notion_App/Models) の JsonPropertyName が入力キーを決める。各Functionの Run が本文を読み、System.Text.Json で変換し、検証結果とサービスの戻り値から IActionResult を返す。
- 書籍は書誌と表紙を別々に取得する。音楽のジャケット本体は現在Functionが直接ダウンロードする。飲食店の検索順・URL判定・写真の変換もFunctionが担当する。
- 新しい外部サービスとの通信やNotion用JSONの組み立てはライブラリに置く。既存の直接通信を移す場合は、失敗時の挙動を先に確認する。

## 新しいエンドポイントの追加

1. ショートカットが送るJSON例、未指定時の動作、戻り値を決め、[技術仕様](TECHNICAL_SPECIFICATION.md)に反映する。
2. リクエストモデルとFunctionを追加し、新しい依存があればライブラリの公開契約、Program.cs の登録、必要な設定を確認する。
3. 両リポジトリをビルドする。ライブラリ変更を先に利用可能にし、既存の入力と新しい入力の両方を確認してからショートカットを切り替える。
