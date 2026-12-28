import {
  ActionIcon,
  Button,
  CloseButton,
  createTheme,
  type CSSVariablesResolver,
  Input,
  Menu,
  Modal,
  Notification,
  Paper,
  PasswordInput,
  Radio,
  SegmentedControl,
  Select,
  Switch,
  Checkbox,
} from '@mantine/core';
import { navy, red, teal } from './colors';
import classes from './theme.module.css';

/** The smallest side of everything that can be pressed. */
export const target = '2.75rem';

const touchHeight = { root: { '--button-height': target } };

const calendar = {
  hideOutsideDates: true,
  // No red for Saturday and Sunday. Red says that something is wrong.
  weekendDays: [],
  ariaLabels: {
    nextMonth: 'Next month',
    previousMonth: 'Previous month',
    nextYear: 'Next year',
    previousYear: 'Previous year',
    nextDecade: 'Next ten years',
    previousDecade: 'Previous ten years',
  },
};

/** In a field, the calendar takes the size of the field, which makes its days a little too small. */
const calendarSizes = {
  day: classes.square,
  calendarHeaderControl: classes.square,
  calendarHeaderLevel: classes.row,
  monthsListControl: classes.row,
  yearsListControl: classes.row,
};

/**
 * The look of every Mantine component in one place. A page sets no sizes and no colors of its own: fields and buttons are 44 pixels high
 * here, and their text is 16 pixels, because phones zoom into fields with smaller text.
 */
export const theme = createTheme({
  primaryColor: 'navy',
  primaryShade: { light: 8, dark: 5 },
  colors: { navy, teal, red },
  black: '#212529',
  defaultRadius: 'md',
  fontFamily: 'system-ui, -apple-system, "Segoe UI", Roboto, "Helvetica Neue", Arial, sans-serif',
  headings: {
    fontWeight: '600',
    sizes: {
      h1: { fontSize: '1.625rem', lineHeight: '1.3' },
      h2: { fontSize: '1.25rem', lineHeight: '1.4' },
      h3: { fontSize: '1.0625rem', lineHeight: '1.4' },
    },
  },
  respectReducedMotion: true,
  cursorType: 'pointer',
  components: {
    ActionIcon: ActionIcon.extend({
      defaultProps: { size: 'xl', variant: 'subtle', color: 'gray' },
    }),
    Button: Button.extend({
      defaultProps: { size: 'md' },
      vars: () => touchHeight,
      classNames: {
        root: classes.button,
        inner: classes.buttonInner,
        label: classes.buttonLabel,
      },
    }),
    CloseButton: CloseButton.extend({ defaultProps: { size: 'xl', iconSize: 20 } }),
    // A star at a label explains nothing. A field that may stay empty says so in its label.
    InputWrapper: Input.Wrapper.extend({ defaultProps: { withAsterisk: false, size: 'md' } }),
    Input: Input.extend({
      defaultProps: { size: 'md' },
      vars: () => ({ wrapper: { '--input-height': target }, input: {} }),
      classNames: { input: classes.field },
    }),
    PasswordInput: PasswordInput.extend({
      defaultProps: {
        visibilityToggleButtonProps: { 'aria-label': 'Show the password', size: 'xl' },
        visibilityToggleFocusable: true,
        rightSectionWidth: target,
      },
      vars: () => ({ root: { '--psi-button-size': target } }),
      classNames: { input: classes.field },
    }),
    Select: Select.extend({
      defaultProps: { allowDeselect: false, maxDropdownHeight: 280 },
      classNames: { option: classes.row },
    }),
    Checkbox: Checkbox.extend({
      defaultProps: { size: 'md' },
      classNames: { inner: classes.control, input: classes.box, label: classes.controlLabel },
    }),
    Radio: Radio.extend({
      defaultProps: { size: 'md' },
      classNames: { inner: classes.control, radio: classes.box, label: classes.controlLabel },
    }),
    Switch: Switch.extend({
      defaultProps: { size: 'md' },
      classNames: { track: classes.control, label: classes.controlLabel },
    }),
    SegmentedControl: SegmentedControl.extend({
      defaultProps: { size: 'sm' },
      classNames: { control: classes.segments, label: classes.segment },
    }),
    Menu: Menu.extend({
      defaultProps: { shadow: 'sm', position: 'bottom-end', offset: 12 },
      classNames: { item: classes.row },
    }),
    Modal: Modal.extend({
      defaultProps: {
        centered: true,
        closeButtonProps: { 'aria-label': 'Close' },
        overlayProps: { backgroundOpacity: 0.45 },
      },
      classNames: { title: classes.dialogTitle, content: classes.dialog },
    }),
    Notification: Notification.extend({
      defaultProps: { closeButtonProps: { 'aria-label': 'Close' } },
    }),
    Paper: Paper.extend({ defaultProps: { withBorder: true } }),
    // Named and not imported, so that the date fields load only with the pages that have them.
    DatePicker: { defaultProps: { size: 'lg', ...calendar } },
    DatePickerInput: { defaultProps: { size: 'md', ...calendar }, classNames: calendarSizes },
    DateTimePicker: {
      defaultProps: {
        size: 'md',
        ...calendar,
        submitButtonProps: { 'aria-label': 'Use this time' },
      },
      classNames: { ...calendarSizes, submitButton: classes.square },
    },
    // The calendar that opens from a field names itself after an id that the field does not have. This is the name it falls back to.
    PopoverDropdown: { defaultProps: { 'aria-label': 'Choose a value' } },
    // With its lists, the time picker needs no select of the browser for AM and PM.
    TimePicker: {
      defaultProps: {
        size: 'md',
        format: '12h',
        withDropdown: true,
        // At the end of the document, its lists would be outside of the calendar, and a click there would close it.
        popoverProps: { withinPortal: false },
        hoursInputLabel: 'Hours',
        minutesInputLabel: 'Minutes',
        amPmInputLabel: 'AM or PM',
      },
      classNames: {
        fieldsGroup: classes.timeFields,
        field: classes.timeField,
        control: classes.square,
      },
    },
  },
});

/**
 * The colors that Mantine gives by name. Its own grays and reds for small text do not have enough contrast (WCAG AA). `theme.test.ts`
 * checks these.
 */
export const colorVariables: CSSVariablesResolver = () => ({
  variables: {},
  light: {
    '--app-page': '#f8f9fa',
    '--app-line': '#dee2e6',
    '--app-accent': teal[5],
    '--mantine-color-body': '#ffffff',
    '--mantine-color-text': '#212529',
    '--mantine-color-dimmed': '#565e66',
    '--mantine-color-placeholder': '#6a727a',
    '--mantine-color-anchor': navy[8],
    '--mantine-color-error': red[7],
    '--mantine-color-default-border': '#ced4da',
  },
  dark: {
    '--app-page': '#1a1b1d',
    '--app-line': '#393b3f',
    '--app-accent': teal[4],
    '--mantine-color-body': '#242528',
    '--mantine-color-text': '#e3e5e8',
    '--mantine-color-dimmed': '#a9adb3',
    '--mantine-color-placeholder': '#92969d',
    '--mantine-color-anchor': navy[3],
    '--mantine-color-error': red[3],
    // The quiet buttons. Mantine makes their ground nearly black, and red text nearly white.
    '--mantine-color-navy-light': '#2d3557',
    '--mantine-color-navy-light-hover': '#353f67',
    '--mantine-color-navy-light-color': navy[1],
    '--mantine-color-red-light': '#45272b',
    '--mantine-color-red-light-hover': '#522d32',
    '--mantine-color-red-light-color': red[2],
    '--mantine-color-default': '#2c2e32',
    '--mantine-color-default-hover': '#36383d',
    '--mantine-color-default-border': '#4a4d53',
  },
});
