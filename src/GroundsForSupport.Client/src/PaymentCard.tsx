import { useState } from 'react';

export type Payment = {
  id: string;
  name: string;
  amount: number;
  message?: string;
  createdAtUnix: number;
};

type ReplayStatus = 'idle' | 'replaying' | 'replayed' | 'error';

export default function PaymentCard({
  payment,
  onReplay,
}: {
  payment: Payment;
  onReplay?: (paymentId: string) => Promise<void>;
}) {
  const [replayStatus, setReplayStatus] = useState<ReplayStatus>('idle');
  const formattedPayment = payment.amount / 100;

  const date = new Date(payment.createdAtUnix);
  const userLocale = navigator.language || 'en-US';
  const formattedDate = date.toLocaleDateString(userLocale, {
    year: 'numeric',
    month: 'numeric',
    day: 'numeric',
    hour: 'numeric',
    minute: '2-digit',
    hour12: true,
  });

  async function handleReplayClick() {
    if (!onReplay) {
      return;
    }

    setReplayStatus('replaying');

    try {
      await onReplay(payment.id);
      setReplayStatus('replayed');
    } catch {
      setReplayStatus('error');
    }
  }

  return (
    <div className='payment-card'>
      <div className='header'>
        <div className='left'>
          <img
            src='/espresso.png'
            alt='Avatar'
          />
        </div>
        <div className='right'>
          <div className='info'>
            <div>{payment.name}</div>
            <div className='date'>{formattedDate}</div>
          </div>
          <div className='details'>
            <div className='amount'>${formattedPayment.toFixed(2)}</div>
          </div>
        </div>
      </div>
      {payment.message && <div className='message'>{payment.message}</div>}
      {onReplay && (
        <div className='actions'>
          <button
            type='button'
            className='replay-button'
            disabled={replayStatus === 'replaying'}
            onClick={() => void handleReplayClick()}
          >
            {replayStatus === 'replaying' ? 'Replaying...' : 'Replay TTS'}
          </button>
          {replayStatus === 'replayed' && (
            <span className='replay-feedback replay-success'>Replayed!</span>
          )}
          {replayStatus === 'error' && (
            <span className='replay-feedback error-message'>Failed to replay message.</span>
          )}
        </div>
      )}
    </div>
  );
}
