# AGENTS.md

この .NET 10 の Azure Functions APIはiPhoneショートカットからのHTTP入力を検証し、[Experience2Notion](https://github.com/sasakura870/Experience2Notion) のサービスを呼び出します。

## 着手前

- 手動・定期の保守候補を扱うときは[自律保守の判断基準](docs/autonomous-maintenance.md)から該当するSkillを選び、実装前に権限、重複、互換性を確認する。

- [構成と配置方針](docs/PROJECT_OVERVIEW.md)で対象の処理と呼び出し元を特定し、[技術仕様](docs/TECHNICAL_SPECIFICATION.md)と実装を照合する。環境構築は[セットアップ](docs/SETUP_GUIDE.md)、テストの調査・追加・レビュー・リファクタリングは[テスト実装規約](docs/testing-guidelines.md)を参照する。
- Issueの対応内容、受け入れ条件、対象外、制約、影響範囲、実装の手掛かりを確認する。事実・仮説・未確認事項を分け、コードで確認できる点は調べる。互換性や保存結果に関わる判断が残る場合は着手前に確認する。
- 調査のみならGitHub DiscussionsのQ&Aで[調査テンプレート](.github/DISCUSSION_TEMPLATE/q-a.yml)を使う。利用できなければ依頼元に回答する。調査中はコード・設定・文書・Notionのデータを変更せず、不要な外部通信を避ける。結論に根拠を添え、変更に移る際は合意した内容をIssueに引き継ぎ、関連するDiscussionと相互リンクする。

## 実装と互換性

- Functionは入力検証と処理順の制御を担当する。新しい外部通信はライブラリのサービスにまとめ、利用するサービスを `Program.cs` に登録する。C#はUTF-8 BOM付きで保存する。
- POST、Function認可、JSONキー、成功時の `url`、エラー形式はショートカットとの契約。変更時はショートカットの修正要否と適用順序を確認する。
- 飲食店では5行住所の扱い、店名→店名と住所の検索順、ページ上限、店舗URLの判定を維持する。Braveの0件判定は例外の文言に依存する。APIエラーで再検索しない。
- 依頼と無関係な変更を避ける。APIキー、DB ID、関数キー、ローカル設定をコミットしない。住所、画像、リクエスト本文や秘密情報をログやGitHubに追加しない。

## 検証とGitHub

- コード変更後はルートで `dotnet build` を実行する。同じ親ディレクトリにライブラリが必要。 自動テストでは外部通信をモック化する。
- 文書、Issue、PR、レビュー、コードコメントは日本語、識別子は英語で書く。ただし、テストメソッド名は[テスト実装規約](docs/testing-guidelines.md)に従い日本語で書く。GitHub操作には原則 `gh` を使い、ブランチ名は `codex/iss123_short_description` を基本とする。
- 変更には[バグ](.github/ISSUE_TEMPLATE/0_bug.md)、[機能変更](.github/ISSUE_TEMPLATE/1_enhancement.md)、[保守](.github/ISSUE_TEMPLATE/2_maintenance.md)から選ぶ。[PRテンプレート](.github/PULL_REQUEST_TEMPLATE.md)に受け入れ条件を原文のまま転記し、項目ごとに対応と確認結果を示す。
- 手動確認には前提・手順・期待結果を記す。未実施の検証、理由、残るリスクを明記する。両リポジトリを変更する場合はPRを相互に参照し、適用順を示す。個別の作業記録はIssue・PRに残し、恒久的な仕様・方針を文書に反映する。
