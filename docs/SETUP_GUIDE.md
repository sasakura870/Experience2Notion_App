# セットアップ

## ビルド

.NET 9 SDKを用意し、次の2つを同じ親ディレクトリに配置する。[プロジェクト参照](../Experience2Notion_App/Experience2Notion_App.csproj)は相対パスで解決される。

```text
Experience2Notion/Experience2Notion/Experience2Notion.csproj
Experience2Notion_App/Experience2Notion_App/Experience2Notion_App.csproj
```

Appのリポジトリルートで実行する。参照先が見つからない場合は上記の階層とディレクトリ名を確認する。

```powershell
dotnet --list-sdks
dotnet restore
dotnet build --no-restore
```

## ローカル起動

Azure Functions Core Tools v4 を用意する。ローカルでは host.json と同じ階層の `local.settings.json` の Values に、AzureではFunction Appのアプリケーション設定に値を登録する。ローカル設定ファイルはコミットしない。

| 用途 | 設定 |
| --- | --- |
| ワーカー | `FUNCTIONS_WORKER_RUNTIME` を `dotnet-isolated` に設定 |
| ホスト用ストレージ | Azurite利用時は起動して `AzureWebJobsStorage` に `UseDevelopmentStorage=true` を設定 |
| 全Function | `NOTION_API_KEY`、`NOTION_DB_ID` |
| 書籍 | `GOOGLE_BOOKS_API_KEY` |
| 飲食店 | `BRAVE_SEARCH_API_KEY` |

音楽は現在MusicBrainzを使うためSpotifyの認証情報は不要。Notion連携には検証用DBを指定し、プロパティとアクセス権を確認する。NotionClient の生成時点でDBの読み取りが発生する。

```powershell
Set-Location ./Experience2Notion_App
func start
```

起動ログのFunction名とURLを確認する。[リクエスト例](../README.md)の写真は説明用の文字列なので、写真なしの確認には空配列を使う。実際のPOSTでは外部APIの利用やページ作成が発生する。実機確認では検証用データを使い、返されたURLから想定したページを開けることを確認する。
