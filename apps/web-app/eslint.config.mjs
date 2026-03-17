import { config } from "@repo/config-eslint/next";

/** @type {import("eslint").Linter.Config} */
export default [
  ...config,
  {
    files: ["src/**/*.ts", "src/**/*.tsx"],
    rules: {
      "no-undef": "off",
    },
  },
];
