import Link from "next/link";

export default async function Home() {
  return (
    <main className="min-h-screen space-y-4 p-8">
      <h1 className="text-2xl font-semibold">Home</h1>
      <div className="flex gap-4 text-sm underline underline-offset-4">
        <Link href="/login">Login</Link>
        <Link href="/protected">Protected page</Link>
      </div>
    </main>
  );
}
