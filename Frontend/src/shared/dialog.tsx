import { Modal, type ModalProps } from '@mantine/core';
import { useIsPhone } from './use-is-phone';

type Props = Pick<ModalProps, 'opened' | 'onClose' | 'children' | 'size'> & { title: string };

/** A dialog with a form or a longer text. It fills the screen of a phone, so that the keyboard leaves room for the fields. */
export function Dialog(props: Props) {
  return <Modal fullScreen={useIsPhone()} {...props} />;
}
