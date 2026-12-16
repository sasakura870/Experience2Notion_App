# Experience2Notion_App

Experience2Notion_App は、個人の Notion データベースに感想ページを作成するための Azure Functions API です。iPhone ショートカットから呼び出され、クラスライブラリ `Experience2Notion` を利用して書籍、音楽アルバム、飲食店のページ作成を行います。

## 全体の流れ

1. iPhone で「Notionページを作成」ショートカットを起動する。
2. ショートカットがページ種別に応じた情報を取得する。
3. ショートカットがこの Azure Functions API を呼び出す。
4. API が `Experience2Notion` ライブラリを利用し、外部サービス検索や Notion ページ作成を行う。
5. API のレスポンスをもとに、iPhone 側で作成された Notion ページを開く。

## エンドポイント

すべて HTTP トリガー (POST) で、認可レベルは `Function` です。リクエストボディは JSON です。

### CreateBookPage

ISBN をもとに Google Books で書籍情報を検索し、表紙画像を取得して Notion に書籍ページを作成します。

```json
{
    "isbn": "9784041026221"
}
```

### CreateMusicAlbumPage

アルバム名とアーティスト名をもとに MusicBrainz でアルバム情報を検索し、ジャケット画像を取得して Notion に音楽アルバムページを作成します。

```json
{
    "title": "アルバム名",
    "artist": "アーティスト名"
}
```

### CreateRestaurantPage

店名と住所をもとに Brave Search API で食べログの店舗ページを検索し、渡された写真をアップロードして Notion に飲食店ページを作成します。

```json
{
    "name": "店名",
    "address": "店名\n郵便番号\n市町村\n番地\n国",
    "visit_date": "2026-07-09",
    "photos": ["<Base64エンコードされた画像>"]
}
```

- `address` は iPhone ショートカットが取得する 5 行形式 (1行目: 店名、2行目: 郵便番号、3行目: 市町村、4行目: 番地、5行目: 国) を想定しています。
- `photos` は Base64 エンコードされた JPEG 画像の配列です。

### レスポンス

成功時は HTTP 200 で `{"url":"https://example.com/page"}` の形で作成ページのURLを返します。必須入力の不足などは400です。例外の扱いは[技術仕様](docs/TECHNICAL_SPECIFICATION.md)を参照してください。

## ビルドと実行

.NET 10 SDKと、このリポジトリと同じ親ディレクトリに配置した [Experience2Notion](https://github.com/sasakura870/Experience2Notion) が必要です。リポジトリルートで `dotnet build` を実行します。実行時の環境変数とローカル起動手順は[セットアップ](docs/SETUP_GUIDE.md)にまとめています。

[開発ドキュメント](docs/README.md) · [AI向け作業ルール](AGENTS.md)
