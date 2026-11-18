import { useMemo } from "react";
import { Image } from "@mantine/core";

/** Previews a local file; the object URL is revoked once loaded (Mantine Dropzone pattern). */
export function FilePreview({ file, alt }: { file: File; alt: string }) {
  const url = useMemo(() => URL.createObjectURL(file), [file]);
  return (
    <Image
      src={url}
      alt={alt}
      h={120}
      radius="md"
      fit="cover"
      onLoad={() => URL.revokeObjectURL(url)}
    />
  );
}
