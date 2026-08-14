# Supabaseランキングのセットアップ

1. Supabaseでプロジェクトを作成します。
2. **Authentication > Providers** で匿名サインインを有効にします。
3. **SQL Editor** で `leaderboard_setup.sql` を実行します。
4. Unityで `Assets/Resources/SupabaseConfig.asset` を選択し、次を入力します。
   - Project URL：`https://<project-ref>.supabase.co`
   - Publishable key：Supabase設定画面にある `sb_publishable_...` キー
5. secret keyまたは`service_role`キーは、絶対にUnityプロジェクトへ保存しないでください。
6. Unityでいずれかのステージを開き、匿名認証、スコア送信、上位10件表示を確認します。

旧記録を移行するときは `legacy_import.sql` の手順に従ってください。誤ってデータを
取り込まないよう、移行処理はDBセットアップから分離しています。

広く一般公開する前に、Supabase Authのレート制限を見直し、CAPTCHA/Turnstileまたは
Edge Functionの追加を検討してください。クライアント計算スコアでは完全なチート防止はできません。
