import { useState } from "react";
import { Link, useNavigate } from "react-router";
import {
  Alert,
  Anchor,
  Button,
  Grid,
  Group,
  NumberInput,
  Paper,
  Stack,
  TagsInput,
  Text,
  Textarea,
  TextInput,
  Title,
} from "@mantine/core";
import { DateTimePicker } from "@mantine/dates";
import { schemaResolver, useForm } from "@mantine/form";
import { modals } from "@mantine/modals";
import { notifications } from "@mantine/notifications";
import { IconSparkles } from "@tabler/icons-react";
import dayjs from "dayjs";
import { isDemo } from "../../api/client";
import { useRemoveImage, useSaveAuction, useSuggestDetails } from "../../api/mutations";
import { useAiStatus } from "../../api/queries";
import type { Auction } from "../../api/types";
import { QueryError } from "../../components/QueryError";
import { CATEGORIES } from "../../lib/filters";
import { errorMessage } from "../../lib/format";
import {
  AI_PHOTOS_MAX,
  AUCTION_DESCRIPTION_MAX,
  AUCTION_NAME_MAX,
  MONEY_MAX,
} from "../../lib/limits";
import { toCategorySpelling, uniqueTags } from "../../lib/tags";
import {
  auctionSchema,
  toAuctionInput,
  toFormValues,
  type AuctionFormValues,
} from "./auctionSchema";
import { PhotoPicker } from "./PhotoPicker";

/** Create/edit form. Give it `key={auction?.id ?? "new"}` so it resets per auction. */
export function AuctionForm({ auction }: { auction?: Auction }) {
  const navigate = useNavigate();
  // Set once the auction exists, so retrying after a failed upload does not create a duplicate.
  const [savedId, setSavedId] = useState(auction?.id);
  const [files, setFiles] = useState<File[]>([]);
  const save = useSaveAuction();
  const suggest = useSuggestDetails();
  const aiStatus = useAiStatus();
  const removeImage = useRemoveImage(savedId);

  const form = useForm<AuctionFormValues>({
    initialValues: toFormValues(auction),
    validate: schemaResolver(auctionSchema, { sync: true }),
  });

  const busy = save.isPending || suggest.isPending || removeImage.isPending;
  const aiAvailable = aiStatus.data?.available === true;
  // Checked against false so the note doesn't flash while the status is still loading.
  const aiOff = aiStatus.isError || aiStatus.data?.available === false;
  const canSuggest = files.length > 0;

  const submit = form.onSubmit((values) => {
    save.mutate(
      {
        id: savedId,
        input: toAuctionInput(auctionSchema.parse(values)),
        files,
        onAuctionSaved: setSavedId,
        onImageUploaded: (file) => setFiles((current) => current.filter((item) => item !== file)),
      },
      {
        onSuccess: (saved) => {
          notifications.show({
            color: "forest",
            message: auction
              ? "Your auction has been updated."
              : "Your auction is published. Bidding opens at the scheduled time.",
          });
          void navigate(`/auctions/${saved.id}`);
        },
      },
    );
  });

  const fillSuggestion = () =>
    suggest.mutate(files.slice(0, AI_PHOTOS_MAX), {
      onSuccess: (suggestion) => {
        const { title, description, tags } = form.getValues();
        form.setValues({
          title: title.trim() ? title : suggestion.title,
          description: description.trim() ? description : suggestion.description,
          tags: uniqueTags([...tags, ...suggestion.tags.map(toCategorySpelling)]),
        });
        notifications.show({
          message: isDemo
            ? "Demo suggestion added. Review the text before publishing."
            : "Suggestion added. Check the name, description and tags before you save.",
        });
      },
    });

  const confirmRemoveImage = (imageId: number) =>
    modals.openConfirmModal({
      title: "Delete this photo?",
      children: <Text size="sm">The photo is removed from the listing immediately.</Text>,
      labels: { confirm: "Delete photo", cancel: "Keep photo" },
      confirmProps: { color: "red" },
      onConfirm: () =>
        removeImage.mutate(imageId, {
          onError: (error) => notifications.show({ color: "red", message: errorMessage(error) }),
        }),
    });

  return (
    <form onSubmit={submit} noValidate>
      <Grid gap="lg">
        <Grid.Col span={{ base: 12, md: 8 }}>
          <Stack gap="lg">
            <Paper component="section" aria-labelledby="details-title">
              <Group justify="space-between" mb="xs">
                <Title order={2} size="h4" id="details-title">
                  Details
                </Title>
                <Button
                  variant="light"
                  size="xs"
                  leftSection={<IconSparkles size={16} />}
                  disabled={!aiAvailable || !canSuggest || busy}
                  loading={suggest.isPending}
                  onClick={fillSuggestion}
                >
                  {isDemo ? "Demo suggestion" : "Suggest with AI"}
                </Button>
              </Group>
              <Text size="sm" c="dimmed" mb="md">
                Add a new photo to get a suggested name, description and tags. Suggestions only fill
                empty fields and add tags, so always check them.
              </Text>
              {aiOff && (
                <Text size="sm" c="dimmed" mb="md">
                  AI suggestions aren't available right now.
                </Text>
              )}
              {suggest.isError && <QueryError error={suggest.error} title="No suggestion" />}
              <Stack gap="md">
                <TextInput
                  label="Item name"
                  placeholder="e.g. Oak reading chair, 1960s"
                  maxLength={AUCTION_NAME_MAX}
                  withAsterisk
                  {...form.getInputProps("title")}
                />
                <Textarea
                  label="Description"
                  placeholder="Include the condition, dimensions and anything a buyer should know."
                  maxLength={AUCTION_DESCRIPTION_MAX}
                  autosize
                  minRows={6}
                  withAsterisk
                  {...form.getInputProps("description")}
                />
                <TagsInput
                  label="Tags"
                  description="Press Enter after each tag. Categories are tags too."
                  data={CATEGORIES}
                  clearable
                  {...form.getInputProps("tags")}
                />
              </Stack>
            </Paper>

            <Paper component="section" aria-labelledby="photos-title">
              <Title order={2} size="h4" id="photos-title" mb="xs">
                Photos
              </Title>
              <Text size="sm" c="dimmed" mb="md">
                Show a few angles and any imperfections. New photos upload when you save.
              </Text>
              <PhotoPicker
                images={auction?.images ?? []}
                files={files}
                disabled={busy}
                onAddFiles={(added) => setFiles((current) => [...current, ...added])}
                onRemoveFile={(file) =>
                  setFiles((current) => current.filter((item) => item !== file))
                }
                onRemoveImage={(image) => confirmRemoveImage(image.id)}
              />
            </Paper>
          </Stack>
        </Grid.Col>

        <Grid.Col span={{ base: 12, md: 4 }}>
          <Paper component="section" aria-labelledby="auction-title" pos="sticky" top={88}>
            <Title order={2} size="h4" id="auction-title" mb="md">
              Pricing and schedule
            </Title>
            <Stack gap="md">
              <NumberInput
                label="Starting price (HUF)"
                min={1}
                max={MONEY_MAX}
                withAsterisk
                {...form.getInputProps("startingPrice")}
              />
              <NumberInput
                label="Minimum bid increment (HUF)"
                description="The first bid must be at least the starting price plus one increment."
                min={1}
                max={MONEY_MAX}
                withAsterisk
                {...form.getInputProps("bidIncrement")}
              />
              <DateTimePicker
                label="Starts at"
                description="Your local time"
                minDate={dayjs().format("YYYY-MM-DD")}
                withAsterisk
                {...form.getInputProps("startsAt")}
              />
              <DateTimePicker
                label="Ends at"
                description="Your local time"
                minDate={form.values.startsAt ?? undefined}
                withAsterisk
                {...form.getInputProps("endsAt")}
              />
              <Text size="sm" c="dimmed">
                You can edit or delete the listing until it starts. Once bidding opens, you can only
                close or cancel it.
              </Text>
              {save.isError && <QueryError error={save.error} title="Not saved" />}
              <Button
                type="submit"
                size="md"
                fullWidth
                loading={save.isPending}
                disabled={busy && !save.isPending}
              >
                {savedId ? "Save auction" : "Publish auction"}
              </Button>
              {savedId && !auction && (
                <Alert color="gray" p="xs">
                  <Anchor component={Link} to={`/auctions/${savedId}`} size="sm">
                    View the saved auction
                  </Anchor>
                </Alert>
              )}
            </Stack>
          </Paper>
        </Grid.Col>
      </Grid>
    </form>
  );
}
