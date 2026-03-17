import { headers } from "next/headers";
import { redirect } from "next/navigation";

import { AuthActions } from "components/auth-actions";
import { auth } from "lib/auth";

export default async function LoginPage() {
  const session = await auth.api.getSession({
    headers: await headers(),
  });

  if (session) {
    redirect("/protected");
  }

  return (
    <main className="flex min-h-screen items-center justify-center p-8">
      <div className="space-y-4 text-center">
        <h1 className="text-2xl font-semibold">Sign in</h1>
        <p className="text-sm text-muted-foreground">
          Use your Google account to access the protected route.
        </p>
        <AuthActions variant="sign-in" />
      </div>
    </main>
  );
}
