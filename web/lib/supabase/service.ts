// Yalnızca sunucuda kullanılır: RLS'i aşar.
import { createClient } from "@supabase/supabase-js";

export const servisIstemci = () =>
  createClient(process.env.NEXT_PUBLIC_SUPABASE_URL!, process.env.SUPABASE_SERVICE_ROLE_KEY!, {
    auth: { persistSession: false, autoRefreshToken: false },
  });
