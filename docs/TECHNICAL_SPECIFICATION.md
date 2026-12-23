# HTTP API仕様

3つとも POST、AuthorizationLevel.Function。入力は[READMEのJSON例](../README.md)を参照する。成功時は200で、ライブラリの CreatePageResponse が持つ `url` を返す。以下の400は BadRequestObjectResult にメッセージを渡す場合を示す。

## [CreateBookPage](../Experience2Notion_App/CreateBookPageFunction.cs)

- 本文がJSONの null または `isbn` が未指定・空白なら400。ISBNの桁数は検査しない。
- Google Booksで検索し、Open Libraryを優先して表紙を取得する。取得したMIME型で画像をアップロードし、タイトル、著者（欠落時は空配列）、リンク、出版日、画像IDで登録する。
- 検索結果なしや表紙なしなどの Experience2NotionException は400に変換する。

## [CreateMusicAlbumPage](../Experience2Notion_App/CreateMusicAlbumPageFunction.cs)

- アルバム検索が503で終了した場合は、画像取得・登録を行わずHTTP 503で再実行を案内する。候補なしは従来どおり400。登録時の503にはこの案内を適用しない。

- 本文がJSONの null、`title` または `artist` が未指定・空白、あるいは検索結果が null なら400。
- MusicAlbumSearchClient がMusicBrainzとCover Art Archiveを参照する。Spotifyへの切り替えはない。先頭画像のURLからFunctionが HttpClient で取得し、JPEGとしてアップロードする。
- 画像候補がない場合も空のバイト配列でアップロードを試みる。検索結果の名前、アーティスト一覧、外部URL、発売日、画像IDを渡す。Run に例外を400に変換する catch はない。

## [CreateRestaurantPage](../Experience2Notion_App/CreateRestaurantPageFunction.cs)

1. JSONの null、`name` または `address` の未指定・空白は400。住所は店名、郵便番号、市町村、番地、国の5行を想定し、LFで分割する。3・4行目を連結して半角・全角スペースと半角カンマを除く。行数チェックはない。
2. Braveで店名のみ、次に店名と整形済み住所で検索する。各クエリは MaxSearchPages が3で、offset 0～2の最大計6回。TabelogRegex に合う店舗トップURLで、タイトルに店名を含む最初の候補を使う。
3. 例外の文言に「検索結果が見つかりませんでした」があればそのクエリを打ち切る。両方で該当なしなら400。レート制限など他の Experience2NotionException は再検索せず400にする。
4. 検索結果タイトルの最初の ` - ` より前を店名とする。`visit_date` は DateTime.Parse 後に yyyy-MM-dd へ変換する。`photos` は省略時に空配列。各要素をBase64から復号し、JPEGとして順にアップロードして画像ID一覧を渡す。

## 例外とログ

不正JSON、短い住所の添字エラー、日付・Base64変換失敗、HttpRequestException などはFunction内で400に変換されない。書籍・音楽では本文、飲食店では検索語がログに含まれる経路がある。検証には架空の入力を使い、共有前にログを匿名化する。
