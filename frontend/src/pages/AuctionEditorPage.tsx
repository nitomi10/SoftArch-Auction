import { useParams } from "react-router";
import { Alert } from "@mantine/core";
import { useQuery } from "@tanstack/react-query";
import { auctionQuery, useSession } from "../api/queries";
import { PageHeader } from "../components/PageHeader";
import { PageLoader } from "../components/PageLoader";
import { QueryError } from "../components/QueryError";
import { AuctionForm } from "../features/editor/AuctionForm";

export default function AuctionEditorPage() {
  const { id: param } = useParams();
  const id = param === undefined ? undefined : Number(param);
  const { user } = useSession();
  const auction = useQuery({ ...auctionQuery(id ?? 0), enabled: !!id });

  const header = (
    <PageHeader
      title={id ? "Edit auction" : "Sell an item"}
      description={
        id
          ? "Changes are possible until bidding opens."
          : "Describe your item, add photos and choose when bidding runs."
      }
    />
  );

  if (!id)
    return (
      <>
        {header}
        <AuctionForm key="new" />
      </>
    );
  if (auction.isPending) return <PageLoader />;
  if (auction.isError)
    return <QueryError error={auction.error} onRetry={() => void auction.refetch()} />;
  if (auction.data.sellerId !== user?.id || auction.data.status !== "upcoming")
    return (
      <>
        {header}
        <Alert color="red" role="alert">
          Only your own upcoming auctions can be edited.
        </Alert>
      </>
    );
  return (
    <>
      {header}
      <AuctionForm key={auction.data.id} auction={auction.data} />
    </>
  );
}
