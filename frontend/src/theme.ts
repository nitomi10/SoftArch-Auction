import {
  Anchor,
  Button,
  Card,
  Container,
  createTheme,
  NumberInput,
  Paper,
  Table,
  type MantineColorsTuple,
} from "@mantine/core";

const forest: MantineColorsTuple = [
  "#eef6f2",
  "#dceae3",
  "#b5d4c4",
  "#8bbca3",
  "#68a887",
  "#529b76",
  "#45946c",
  "#36805a",
  "#2b724f",
  "#1c6342",
];

export const theme = createTheme({
  primaryColor: "forest",
  primaryShade: { light: 8, dark: 6 },
  colors: { forest },
  fontFamily: "'Figtree Variable', system-ui, -apple-system, 'Segoe UI', sans-serif",
  headings: { fontFamily: "'Figtree Variable', system-ui, sans-serif", fontWeight: "700" },
  defaultRadius: "md",
  cursorType: "pointer",
  components: {
    Anchor: Anchor.extend({ defaultProps: { underline: "hover" } }),
    Button: Button.extend({ defaultProps: { fw: 600 } }),
    Card: Card.extend({ defaultProps: { withBorder: true, padding: "lg" } }),
    Container: Container.extend({ defaultProps: { size: "xl" } }),
    NumberInput: NumberInput.extend({
      defaultProps: { thousandSeparator: " ", allowDecimal: false, allowNegative: false },
    }),
    Paper: Paper.extend({ defaultProps: { withBorder: true, p: "lg" } }),
    Table: Table.extend({ defaultProps: { verticalSpacing: "sm", highlightOnHover: true } }),
  },
});
