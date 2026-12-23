# Azure Functionsの独立レビュー

実装担当と別の読み取り専用タスクで[共通手順](https://github.com/sasakura870/Experience2Notion/blob/main/docs/independent-review.md)を適用する。隣接するライブラリの信頼済みmainで `python3 scripts/review_gate.py` を使う。関連PRの検証では両headとAppのCIが使ったライブラリのSHAを区別する。共通手順・履歴・組み合わせが確認できない場合は要相談。

| 確認箇所 | 比較する挙動 |
| --- | --- |
| 3つのRunとModels | POST、Function認可、ルートと入力キー、必須値の400、成功時200と `url`、例外と応答形式。Run単体では実ホストの認可やシリアライズは保証できない |
| CreateBookPage | ISBNの空白、候補・画像なしの400、著者欠落と出版日、画像ID |
| CreateMusicAlbumPage | 候補なしの400、検索時503と登録時503の区別、画像なしの処理 |
| CreateRestaurantPage | 5行住所、店名から住所付きの順、各3ページ・合計最大6回、店舗トップ判定、0件と429の区別、写真と画像IDの順序 |
| Program.cs と各コンストラクター | DI登録・寿命、状態共有、初回解決時の外部通信、環境変数 |

## 判定の例

- 合成差分でFunction認可がAnonymousに変われば、箇所・属性差分・認可なしで呼べる影響・確認方法を報告し、`kind=contract` で停止する。テスト漏れが同時にあっても修正しない。
- 既存の429停止を守るモックの回数検証だけが欠け、再現と権限を確認できれば `kind=test_gap` の候補。キーは `app/restaurant/429-stop` とし、同じ原因が再発したら行番号が変わっても停止する。
- 実装担当が許可範囲内でテストだけを修正した後は両側のビルド・全テスト、新しいheadのCI、独立した再レビューを行う。同じPRで累計2回まで。指摘なしでも人間の承認待ちとし、AIは承認・Ready化・マージしない。
