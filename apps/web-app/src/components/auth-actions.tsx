"use client";

import { useRouter } from "next/navigation";
import { useTransition } from "react";

import { Button } from "components/ui/button";
import { authClient } from "lib/auth-client";

type AuthActionsProps = {
  variant: "sign-in" | "sign-out";
};

export function AuthActions({ variant }: AuthActionsProps) {
  const router = useRouter();
  const [isPending, startTransition] = useTransition();

  const handleClick = () => {
    startTransition(async () => {
      if (variant === "sign-in") {
        await authClient.signIn.social({
          provider: "google",
          callbackURL: "/protected",
        });
        return;
      }

      await authClient.signOut();
      router.push("/");
      router.refresh();
    });
  };

  return (
    <Button disabled={isPending} onClick={handleClick} type="button">
      {isPending
        ? variant === "sign-in"
          ? "Redirecting..."
          : "Signing out..."
        : variant === "sign-in"
          ? "Continue with Google"
          : "Sign out"}
    </Button>
  );
}
