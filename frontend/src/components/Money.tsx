import { Box, type BoxProps } from "@mantine/core";
import { formatMoney } from "../lib/format";

/** HUF amount with tabular figures so columns of prices line up. */
export function Money({ value, ...props }: { value: number } & BoxProps) {
  return (
    <Box component="span" style={{ fontVariantNumeric: "tabular-nums" }} {...props}>
      {formatMoney(value)}
    </Box>
  );
}
