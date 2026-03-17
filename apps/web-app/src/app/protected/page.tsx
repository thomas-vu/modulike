import Link from "next/link";
import { headers } from "next/headers";
import { redirect } from "next/navigation";

import { AuthActions } from "components/auth-actions";
import { auth } from "lib/auth";

export default async function ProtectedPage() {
  const session = await auth.api.getSession({
    headers: await headers(),
  });

  if (!session) {
    redirect("/login");
  }

  return (
    <main className="min-h-screen space-y-4 p-8">
      <h1 className="text-2xl font-semibold">Protected page</h1>
      <p className="text-sm text-muted-foreground">
        You are signed in with Better Auth.
      </p>
      <div className="space-y-1 text-sm">
        <p>Name: {session.user.name}</p>
        <p>Email: {session.user.email}</p>
      </div>
      <div className="flex items-center gap-4">
        <AuthActions variant="sign-out" />
        <Link className="text-sm underline underline-offset-4" href="/">
          Back home
        </Link>
      </div>
    </main>
  );
}
