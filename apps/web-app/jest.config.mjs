import nextJest from "next/jest.js";

const createJestConfig = nextJest({
  dir: "./",
});

const customJestConfig = {
  rootDir: ".",
  testEnvironment: "jsdom",
  setupFilesAfterEnv: ["<rootDir>/jest.setup.ts"],
  testMatch: ["<rootDir>/src/**/*.test.ts?(x)"],
  testPathIgnorePatterns: ["/node_modules/", "/.next/"],
  moduleNameMapper: {
    "^config$": "<rootDir>/src/config/index.ts",
    "^(app|components|config|hooks|lib)/(.*)$": "<rootDir>/src/$1/$2",
  },
};

export default createJestConfig(customJestConfig);
