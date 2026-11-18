import { z } from "zod";
import { PASSWORD_MIN, USER_NAME_MAX } from "../../lib/limits";

const email = z.email("Enter a valid email address.");

export const loginSchema = z.object({
  email,
  password: z.string().min(1, "Enter your password."),
});

export const registerSchema = z.object({
  fullName: z
    .string()
    .trim()
    .min(1, "Enter your name.")
    .max(USER_NAME_MAX, `Use at most ${USER_NAME_MAX} characters.`),
  email,
  password: z.string().min(PASSWORD_MIN, `Use at least ${PASSWORD_MIN} characters.`),
});

export const profileSchema = z.object({
  fullName: z
    .string()
    .trim()
    .min(1, "Enter your name.")
    .max(USER_NAME_MAX, `Use at most ${USER_NAME_MAX} characters.`),
  email,
  password: z.union([
    z.literal(""),
    z.string().min(PASSWORD_MIN, `Use at least ${PASSWORD_MIN} characters.`),
  ]),
});
