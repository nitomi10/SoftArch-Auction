import { useState } from "react";
import { AspectRatio, Group, Image, Stack, UnstyledButton } from "@mantine/core";
import { IconPhoto } from "@tabler/icons-react";
import type { AuctionImage } from "../../api/types";
import classes from "./ImageGallery.module.css";

/** Main photo with thumbnails. Give it `key={auctionId}` to reset the selection. */
export function ImageGallery({ images, name }: { images: AuctionImage[]; name: string }) {
  const [selected, setSelected] = useState(0);
  const current = images[Math.min(selected, images.length - 1)];

  return (
    <Stack gap="sm">
      <AspectRatio ratio={4 / 3}>
        {current ? (
          <Image
            src={current.url}
            alt={`${name}, photo ${images.indexOf(current) + 1} of ${images.length}`}
            radius="md"
            width={800}
            height={600}
          />
        ) : (
          <div className={classes.placeholder}>
            <IconPhoto size={56} aria-label="No photo" />
          </div>
        )}
      </AspectRatio>
      {images.length > 1 && (
        <Group gap="xs" role="group" aria-label="Photos">
          {images.map((image, index) => (
            <UnstyledButton
              key={image.id}
              className={classes.thumb}
              aria-label={`Show photo ${index + 1}`}
              aria-pressed={image === current}
              onClick={() => setSelected(index)}
            >
              <Image src={image.url} alt="" w={72} h={54} width={72} height={54} />
            </UnstyledButton>
          ))}
        </Group>
      )}
    </Stack>
  );
}
