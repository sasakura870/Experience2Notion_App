# セットアップ

## ビルド

.NET 10 SDKを用意し、次の2つを同じ親ディレクトリに配置する。[プロジェクト参照](../Experience2Notion_App/Experience2Notion_App.csproj)は相対パスで解決される。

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

Codex Cloud では、隣接するライブラリに `docs/CLOUD_SETUP.md` がある場合は共通の SDK 構築手順も参照する。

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

## CIの再現

PRとmainへのpushで、対象フレームワークに合わせて .NET 10 SDK を使用する。
global.json はインストール済みの10.0系から最新の機能バンドを選ぶ。
通常は隣接する Experience2Notion の main を使用する。Appのソリューションにはライブラリ本体も含まれる。
リポジトリのルートで次を実行する。本番用の環境変数やAPIキーは不要。

```powershell
dotnet --version
dotnet restore
dotnet build --configuration Release --no-restore
dotnet test Experience2Notion_App.UnitTests --configuration Release --no-build -- RunConfiguration.TreatNoTestsAsError=true
dotnet publish Experience2Notion_App -c Release --no-build
```

最後のコマンドはローカルに発行成果物を生成する。Azure へのデプロイは行わない。
`Experience2Notion_App/bin/Release/net10.0/publish` に `host.json`、`worker.config.json`、`Experience2Notion_App.dll` があることを確認する。
`Azure.Functions.Sdk` ではワーカーが関数を検出する。生成されたメタデータを調べる場合は
`dotnet build Experience2Notion_App -c Release -t:Rebuild -p:EmitCompilerGeneratedFiles=true` を実行し、
`obj/Release/net10.0/generated` 配下の `GeneratedFunctionMetadataProvider.g.cs` で
`CreateBookPage`、`CreateMusicAlbumPage`、`CreateRestaurantPage` の登録を確認する。

テスト未検出も失敗とする。確認するには上記のテストコマンドの `--no-build` の直後に
`--filter FullyQualifiedName~NoSuchCase` を追加し、終了コードが0以外になることを確認する。

関連PRを検証するときは、ワークフローがmainに入った後に Actions → CI → Run workflow で
Appの対象ブランチを選び、`library_ref` にライブラリの40桁のコミットSHAを指定する。
存在しない参照は取得ステップで失敗する。公開リポジトリの読み取りに専用トークンは不要。
実行概要に出た両方のSHAを別々の新しいクローンで `git switch --detach <SHA>` により選択し、
上記の手順を実行すれば同じ組み合わせを検証できる。PR時のAppのSHAはテスト用マージコミットなので、
必要に応じて `git fetch origin refs/pull/<PR番号>/merge` で取得する。
