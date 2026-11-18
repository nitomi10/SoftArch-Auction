import { useState } from "react";
import { ActionIcon, Alert, Badge, Group, Image, SimpleGrid, Stack, Text } from "@mantine/core";
import { Dropzone, type FileRejection } from "@mantine/dropzone";
import { IconPhotoPlus, IconTrash, IconUpload, IconX } from "@tabler/icons-react";
import type { AuctionImage } from "../../api/types";
import { IMAGE_MAX_BYTES, IMAGE_MIME } from "../../lib/limits";
import { FilePreview } from "./FilePreview";
import classes from "./PhotoPicker.module.css";

interface PhotoPickerProps {
  images: AuctionImage[];
  files: File[];
  disabled?: boolean;
  onAddFiles: (files: File[]) => void;
  onRemoveFile: (file: File) => void;
  onRemoveImage: (image: AuctionImage) => void;
}

const rejectionMessage = (rejections: FileRejection[]) =>
  `${rejections.length === 1 ? "One photo was" : `${rejections.length} photos were`} not added. Every photo must be a PNG no larger than 5 MB.`;

export function PhotoPicker({
  images,
  files,
  disabled,
  onAddFiles,
  onRemoveFile,
  onRemoveImage,
}: PhotoPickerProps) {
  const [rejected, setRejected] = useState<string | null>(null);

  return (
    <Stack gap="sm">
      <Dropzone
        accept={[IMAGE_MIME]}
        maxSize={IMAGE_MAX_BYTES}
        disabled={disabled}
        onDrop={(accepted) => {
          setRejected(null);
          onAddFiles(accepted);
        }}
        onReject={(rejections) => setRejected(rejectionMessage(rejections))}
        aria-label="Add photos"
      >
        <Group justify="center" gap="md" mih={110} style={{ pointerEvents: "none" }}>
          <Dropzone.Accept>
            <IconUpload size={40} aria-hidden />
          </Dropzone.Accept>
          <Dropzone.Reject>
            <IconX size={40} aria-hidden />
          </Dropzone.Reject>
          <Dropzone.Idle>
            <IconPhotoPlus size={40} aria-hidden />
          </Dropzone.Idle>
          <div>
            <Text fw={600}>Drag photos here or click to choose</Text>
            <Text size="sm" c="dimmed">
              PNG only, up to 5 MB each.
            </Text>
          </div>
        </Group>
      </Dropzone>

      {rejected && (
        <Alert color="red" role="alert" withCloseButton onClose={() => setRejected(null)}>
          {rejected}
        </Alert>
      )}

      {images.length + files.length > 0 && (
        <SimpleGrid cols={{ base: 2, sm: 3 }} spacing="sm">
          {images.map((image, index) => (
            <div key={image.id} className={classes.tile}>
              <Image
                src={image.url}
                alt={`Uploaded photo ${index + 1}`}
                h={120}
                radius="md"
                fit="cover"
              />
              <ActionIcon
                className={classes.remove}
                color="red"
                variant="filled"
                disabled={disabled}
                onClick={() => onRemoveImage(image)}
                aria-label={`Delete uploaded photo ${index + 1}`}
              >
                <IconTrash size={16} />
              </ActionIcon>
            </div>
          ))}
          {files.map((file, index) => (
            <div key={`${file.name}-${file.lastModified}-${index}`} className={classes.tile}>
              {/* File names come from the user's device, so they are never used as labels. */}
              <FilePreview file={file} alt={`New photo ${index + 1}`} />
              <Badge className={classes.newBadge} size="sm">
                New
              </Badge>
              <ActionIcon
                className={classes.remove}
                variant="default"
                disabled={disabled}
                onClick={() => onRemoveFile(file)}
                aria-label={`Remove new photo ${index + 1}`}
              >
                <IconX size={16} />
              </ActionIcon>
            </div>
          ))}
        </SimpleGrid>
      )}
    </Stack>
  );
}
