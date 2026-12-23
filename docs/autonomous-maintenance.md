# Azure Functions の自律保守

Draft作成後は[Appの独立レビュー](independent-review.md)に従い、指摘対応と再レビューの履歴を起点に返す。

定期運用で作ったPRは[Appの実績評価](merge-assessment.md)でマージ後も追跡する。人間の承認を継続する。

手動と定期のどちらでも [ライブラリの共通方針](https://github.com/sasakura870/Experience2Notion/blob/main/docs/autonomous-maintenance.md) を先に適用する。隣接配置なら `../Experience2Notion/docs/autonomous-maintenance.md` をAppのルートから読める。共同変更の検証時は関連PRの版を使い、参照したSHAを記録する。共通方針や実行権限を確認できない場合は調査にとどめる。

[保守判断](../.agents/skills/e2n-app-maintenance/SKILL.md) から [バグ探索](../.agents/skills/e2n-app-bug-hunt/SKILL.md)、[仕様変更調査](../.agents/skills/e2n-app-api-change/SKILL.md)、[リファクタリング評価](../.agents/skills/e2n-app-refactor/SKILL.md) を選ぶ。実装前に [AGENTS.md](../AGENTS.md) と [技術仕様](TECHNICAL_SPECIFICATION.md) を照合する。アプリ固有の制約を共通方針に加え、両方を満たす範囲で作業する。

[Appの定期点検](monitoring.md) に従い、定期点検では調査・報告と許可されたIssue作成までにとどめる。

## 実装前に相談する境界

| 確認先 | 変更前に止める条件 |
| --- | --- |
| 各FunctionのHttpTriggerとModels | POST、Function認可、ルート、入力JSONキー、必須条件、成功時の200と `url`、エラーの形式・ステータス・例外の扱いが変わる |
| CreateRestaurantPageFunction | 5行住所の扱い、店名から住所付きへ進む順序、各3ページの上限、店舗トップ判定、0件時の切替、429で再検索しない条件が変わる |
| Program.csと各コンストラクター | DI登録、シングルトンの状態、設定、起動時や初回解決時の外部通信に影響する |
| ライブラリの呼び出し | 保存する日付や画像IDの順序、空の画像の扱い、Braveの例外判定、API呼び出し回数に影響する |

影響が不明な場合も実装前に止める。現行の観測結果と変更後の期待値、ショートカットの修正要否、適用順を提示する。両方を変更する場合はライブラリを先に利用可能にし、Appを検証してから必要に応じてショートカットを切り替える。

## 実行例

重複のない候補について、許可された操作の範囲内で判定する。表は実際に投稿せずに手順を確認する場合にも使える。

| 区分 | 例 | 動作 |
| --- | --- | --- |
| 調査のみ | 現行の音楽画像なしの挙動を調べる依頼 | 空配列でアップロードを試みる経路を報告する |
| Issue化 | 利用中のFunctions Workerに更新期限があり、起票まで許可されている | 公式根拠、対象バージョン、影響先、期限を整理して起票する |
| Draft PRまで | 許可済みの保守Issueで、写真の入力順と登録IDの順序を固定するテストを追加する | 未対応か確認し、残枠があればモックで検証してDraftにする |
| 事前相談 | 429で再試行する、短い住所で投げる例外を400に変える、認可を変更する | 実装前に停止し、互換性の判断を依頼する |

## 見送りと再開

- 両リポジトリの既存Issue・PRを検索し、原因と期待結果を比較する。同じ写真順のテストが進行中なら既存リンクを報告して見送る。再現根拠のない不具合や効果のない整理も起票しない。
- App用の定期実行や独自のPR枠を増やさない。共通上限に達したら次回へ回す。検証失敗や停止指示では書き込みを止め、共通方針に従って実行中の作業と予約を別々に確認する。
- 共通の実行IDで起点のタスク履歴に両方のSHA、関連Issue・PR、使用枠、未確認事項、停止理由を記録する。再開時に停止原因の解消、承認、最新差分、重複、残枠を再確認する。未完了の検証から再開し、PRを二重作成しない。
- 実データや入力本文を共有しない。Runの単体テストで保証できるのはFunction内の処理まで。ホストの認可やシリアライズは未確認ならその旨を残す。

## 隔離実装手順

Phase 3の共通監視は読み取り・提案と明示許可時の起票まで。Phase 4の別タスクでは[共通手順](https://github.com/sasakura870/Experience2Notion/blob/main/docs/autonomous-maintenance.md#隔離した実装からdraftまで)を適用する。実行ID、両mainの完全SHA、対象Issue・条件原文、権限、検証、両側合計3枠の使用状況を引き継ぐ。Appは専用ブランチに分け、固定した隣接ライブラリとの呼び出し契約を照合する。

バグは修正前失敗と修正後成功、保守は効果と挙動維持を示す。ライブラリ直下で `bash scripts/cloud/verify.sh` と `python3 scripts/test_draft_gate.py` を実行する。push・Draft作成の直前ごとに両側を再検索し、同じ場所で `python3 scripts/draft_gate.py < record.json` を使う。重複、検証失敗、枠不足、契約疑義は停止し、共通手順の再開条件に従う。日本語Draftには条件原文と項目別結果・リスクを記載し、共同変更は相互参照してライブラリから適用する。
