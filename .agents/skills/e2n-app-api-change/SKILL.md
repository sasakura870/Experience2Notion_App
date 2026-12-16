---
name: e2n-app-api-change
description: Experience2Notion_AppのFunctionsランタイム、Worker、参照ライブラリの変更がHTTP契約に及ぼす影響を調べるときに使う。
---

# 仕様変更調査

[作業ルール](../../../AGENTS.md)、[自律保守の判断基準](../../../docs/autonomous-maintenance.md)、[技術仕様](../../../docs/TECHNICAL_SPECIFICATION.md) を確認し、依頼の権限内で進める。

公式変更履歴または関連PRと適用時期を確認する。csprojの対象バージョン、Program.csの登録、HttpTrigger、入力モデル、Runの例外処理まで追跡する。ライブラリ由来なら対象SHAとAppが依存する戻り値・例外文言を対応付ける。

影響のあるFunction、ショートカットの修正要否、確認できないホスト動作を報告する。未確認の設定を推測で変えない。

候補は判断基準に戻して分類する。調査だけの依頼では編集・起票・PR作成に進まない。
