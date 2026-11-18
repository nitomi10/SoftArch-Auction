const moneyFormat = new Intl.NumberFormat("en-HU", {
  style: "currency",
  currency: "HUF",
  maximumFractionDigits: 0,
});
const dateFormat = new Intl.DateTimeFormat("en-GB", { dateStyle: "medium", timeStyle: "short" });

export const formatMoney = (value: number) => moneyFormat.format(value);

export const formatDate = (value: string) => dateFormat.format(new Date(value));

export const errorMessage = (error: unknown) =>
  error instanceof Error && error.message
    ? error.message
    : "Something went wrong. Please try again.";

export const plural = (count: number, singular: string, pluralForm = `${singular}s`) =>
  `${count} ${count === 1 ? singular : pluralForm}`;

/** Accept only same-origin, non-auth paths as post-login redirect targets. */
export function safeRedirect(value: unknown, fallback = "/") {
  return typeof value === "string" &&
    value.startsWith("/") &&
    !value.startsWith("//") &&
    !value.startsWith("/\\") &&
    !["/login", "/register"].includes(value)
    ? value
    : fallback;
}
