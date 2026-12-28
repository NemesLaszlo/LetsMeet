// The breakpoints of Mantine, as variables for media queries: @media (max-width: $below-sm).
// `sm` is a tablet (768), `md` a tablet turned to the side (992), `lg` a computer (1200).
export default {
  plugins: {
    'postcss-preset-mantine': {},
    'postcss-simple-vars': {
      variables: {
        sm: '48em',
        md: '62em',
        lg: '75em',
        'below-sm': '47.99em',
        'below-md': '61.99em',
      },
    },
  },
};
