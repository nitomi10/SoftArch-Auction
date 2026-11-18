import { useNavigate } from "react-router";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { api } from "./client";
import { queryKeys } from "./queries";
import type { AuctionImage, AuctionInput } from "./types";

/** Signing in or out changes per-user fields (isLeading, isMine), so refetch everything. */
function useResetOnSessionChange() {
  const queryClient = useQueryClient();
  return () => queryClient.resetQueries();
}

export function useLogin() {
  const reset = useResetOnSessionChange();
  return useMutation({
    mutationFn: ({ email, password }: { email: string; password: string }) =>
      api.login(email, password),
    onSuccess: reset,
  });
}

export function useRegister() {
  const reset = useResetOnSessionChange();
  return useMutation({
    mutationFn: ({
      fullName,
      email,
      password,
    }: {
      fullName: string;
      email: string;
      password: string;
    }) => api.register(fullName, email, password),
    onSuccess: reset,
  });
}

/**
 * Clears the session after leaving for the home page. Callers should use
 * `mutateAsync` for follow-up work, because the calling component may unmount.
 */
function useEndSession() {
  const navigate = useNavigate();
  const reset = useResetOnSessionChange();
  return async () => {
    await navigate("/", { replace: true });
    await reset();
  };
}

export function useLogout() {
  const endSession = useEndSession();
  return useMutation({ mutationFn: () => api.logout(), onSuccess: endSession });
}

export function useDeleteAccount() {
  const endSession = useEndSession();
  return useMutation({ mutationFn: () => api.deleteProfile(), onSuccess: endSession });
}

export function useUpdateProfile() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (input: Parameters<typeof api.updateProfile>[0]) => api.updateProfile(input),
    onSuccess: (user) => queryClient.setQueryData(queryKeys.session, user),
  });
}

function useInvalidateMoney() {
  const queryClient = useQueryClient();
  return () =>
    Promise.all([
      queryClient.invalidateQueries({ queryKey: queryKeys.balance }),
      queryClient.invalidateQueries({ queryKey: queryKeys.transactions }),
    ]);
}

export function useTransfer() {
  const invalidateMoney = useInvalidateMoney();
  return useMutation({
    mutationFn: ({ type, amount }: { type: "deposits" | "withdrawals"; amount: number }) =>
      api.transfer(type, amount),
    onSuccess: invalidateMoney,
  });
}

export function usePlaceBid(auctionId: number) {
  const queryClient = useQueryClient();
  const invalidateMoney = useInvalidateMoney();
  return useMutation({
    mutationFn: (amount: number) => api.bid(auctionId, amount),
    // Refresh even after a rejected bid: it usually means someone else bid first.
    onSettled: () =>
      Promise.all([
        queryClient.invalidateQueries({ queryKey: queryKeys.auctions }),
        invalidateMoney(),
      ]),
  });
}

export function useAuctionAction(auctionId: number) {
  const queryClient = useQueryClient();
  const invalidateMoney = useInvalidateMoney();
  return useMutation({
    mutationFn: (action: "cancel" | "close" | "delete") => api.action(auctionId, action),
    onSuccess: (_result, action) => {
      if (action === "delete")
        queryClient.removeQueries({ queryKey: queryKeys.auction(auctionId) });
      return Promise.all([
        queryClient.invalidateQueries({ queryKey: queryKeys.auctions }),
        invalidateMoney(),
      ]);
    },
  });
}

export function useRemoveImage(auctionId: number | undefined) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (imageId: number) => api.removeImage(auctionId!, imageId),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: queryKeys.auctions }),
  });
}

export function useSuggestDetails() {
  return useMutation({ mutationFn: (files: File[]) => api.suggest(files) });
}

interface SaveAuctionVariables {
  id: number | undefined;
  input: AuctionInput;
  files: File[];
  onAuctionSaved: (id: number) => void;
  onImageUploaded: (file: File, image: AuctionImage) => void;
}

export class PartialUploadError extends Error {
  constructor(cause: unknown) {
    super(
      `The auction was saved, but a photo could not be uploaded: ${
        cause instanceof Error ? cause.message : "unknown error"
      } Save again to retry; the auction will not be duplicated.`,
    );
    this.name = "PartialUploadError";
  }
}

/**
 * Creates or updates the auction, then uploads new photos one at a time.
 * Callers keep the returned ID so a retry after a failed upload updates the
 * same auction instead of creating a duplicate.
 */
export function useSaveAuction() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: async ({
      id,
      input,
      files,
      onAuctionSaved,
      onImageUploaded,
    }: SaveAuctionVariables) => {
      const auction = id ? await api.update(id, input) : await api.create(input);
      onAuctionSaved(auction.id);
      for (const file of files) {
        try {
          onImageUploaded(file, await api.upload(auction.id, file));
        } catch (error) {
          throw new PartialUploadError(error);
        }
      }
      return auction;
    },
    onSettled: () => queryClient.invalidateQueries({ queryKey: queryKeys.auctions }),
  });
}
