export const AUCTION_NAME_MAX = 120;
export const AUCTION_DESCRIPTION_MAX = 5000;
export const USER_NAME_MAX = 100;
/** `PasswordOptions.RequiredLength` in the backend's `AddDataLayer`. */
export const PASSWORD_MIN = 12;
/** Shown next to password fields; the rules mirror ASP.NET Core Identity's default `PasswordOptions`. */
export const PASSWORD_HINT = `At least ${PASSWORD_MIN} characters, with an uppercase and a lowercase letter, a digit and a symbol.`;
export const MONEY_MAX = 1_000_000_000;
export const IMAGE_MAX_BYTES = 5 * 1024 * 1024;
export const IMAGE_MIME = "image/png";
/** The backend's AI suggestion endpoint accepts at most this many photos. */
export const AI_PHOTOS_MAX = 10;
