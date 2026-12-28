import { Modal, type ModalProps } from '@mantine/core';
import { useRef } from 'react';
import { type DialogLock, DialogLockContext } from './dialog-lock';
import { useIsPhone } from './use-is-phone';

type Props = Pick<ModalProps, 'opened' | 'onClose' | 'children' | 'size'> & { title: string };

/**
 * A dialog with a form or a longer text. It fills the screen of a phone, so that the keyboard leaves room for the fields. While a `Form`
 * inside is being sent, nobody can close it.
 */
export function Dialog({ onClose, children, ...props }: Props) {
  const lock = useRef<DialogLock>(null);

  function close(): void {
    if (!lock.current?.isSending()) onClose();
  }

  return (
    <Modal fullScreen={useIsPhone()} onClose={close} {...props}>
      <DialogLockContext value={lock}>{children}</DialogLockContext>
    </Modal>
  );
}
