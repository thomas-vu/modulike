declare module "@testing-library/react" {
  export const render: any;
  export const screen: any;
  export const waitFor: any;
}

declare module "@testing-library/user-event" {
  const userEvent: any;
  export default userEvent;
}

declare module "@testing-library/jest-dom" {
  const value: unknown;
  export default value;
}
