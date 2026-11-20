import { z } from "zod";
import { PASSWORD_MIN, USER_NAME_MAX } from "../../lib/limits";

const email = z.email("Enter a valid email address.");

const fullName = z
  .string()
  .trim()
  .min(1, "Enter your name.")
  .max(USER_NAME_MAX, `Use at most ${USER_NAME_MAX} characters.`);

/** Mirrors ASP.NET Core Identity's default password validator, so the server rarely rejects a password. */
const password = z
  .string()
  .min(PASSWORD_MIN, `Use at least ${PASSWORD_MIN} characters.`)
  .regex(/[a-z]/, "Add a lowercase letter.")
  .regex(/[A-Z]/, "Add an uppercase letter.")
  .regex(/[0-9]/, "Add a digit.")
  .regex(/[^a-zA-Z0-9]/, "Add a symbol, such as ! or #.");

export const loginSchema = z.object({
  email,
  password: z.string().min(1, "Enter your password."),
});

export const registerSchema = z.object({ fullName, email, password });

export const profileSchema = z.object({
  fullName,
  email,
  password: z.union([z.literal(""), password]),
});
