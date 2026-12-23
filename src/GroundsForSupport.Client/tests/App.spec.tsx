import { afterEach, beforeEach, describe, expect, test, vi } from 'vitest';
import App from '@/App.tsx';
import { render, waitFor } from '@testing-library/react';
import '@testing-library/jest-dom';
import userEvent, { type UserEvent } from '@testing-library/user-event';

describe('profile info', () => {
  beforeEach(() => {
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValue({
        ok: false,
        status: 401,
      }),
    );
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  test('it should display a profile image', () => {
    const screen = render(<App />);

    const profileImage = screen.getByAltText('Profile picture of Stevan Freeborn');

    expect(profileImage).toBeInTheDocument();
  });

  test('it should display name', () => {
    const screen = render(<App />);

    const nameElement = screen.getByRole('heading', { name: 'Stevan Freeborn' });

    expect(nameElement).toBeInTheDocument();
  });
});

describe('form', () => {
  let user: UserEvent;

  const mockFetch = vi.fn();

  beforeEach(() => {
    user = userEvent.setup();
    vi.stubGlobal('fetch', mockFetch);

    mockFetch.mockImplementation((url: URL | string) => {
      if (url.toString().endsWith('/auth/me')) {
        return Promise.resolve({
          ok: false,
          status: 401,
        });
      }

      if (url.toString().endsWith('/payments/create-intent')) {
        return Promise.resolve({
          ok: true,
          json: () =>
            Promise.resolve({
              clientSecret: 'test_client_secret',
            }),
        });
      }

      if (url.toString().endsWith('/payments')) {
        return Promise.resolve({
          ok: true,
          json: () =>
            Promise.resolve({
              totalNumberOfPayments: 0,
              totalNumberOfPages: 0,
              currentPageNumber: 1,
              payments: [],
            }),
        });
      }

      return Promise.resolve({ ok: false, status: 404 });
    });
  });

  afterEach(() => {
    vi.unstubAllGlobals();
    mockFetch.mockReset();
  });

  test('it should have an amount input', () => {
    const screen = render(<App />);

    const amountInput = screen.getByLabelText('Amount');

    expect(amountInput).toBeInTheDocument();
  });

  test('it should have an email input', () => {
    const screen = render(<App />);

    const emailInput = screen.getByLabelText('Email');

    expect(emailInput).toBeInTheDocument();
  });

  test('it should have a button to submit the form', () => {
    const screen = render(<App />);

    const submitButton = screen.getByRole('button', { name: 'Buy' });

    expect(submitButton).toBeInTheDocument();
  });

  test('it should require the amount to be provided', async () => {
    const screen = render(<App />);

    const submitButton = screen.getByRole('button', { name: 'Buy' });

    await user.click(submitButton);

    const errorMessage = screen.getByText('Please enter a valid amount greater than 0.');
    expect(errorMessage).toBeInTheDocument();
  });

  test('it should clear amount error when input changes', async () => {
    const screen = render(<App />);

    const amountInput = screen.getByLabelText('Amount');
    const submitButton = screen.getByRole('button', { name: 'Buy' });

    await user.click(submitButton);

    let errorMessage = screen.queryByText('Please enter a valid amount greater than 0.');
    expect(errorMessage).toBeInTheDocument();

    await userEvent.type(amountInput, '10');

    errorMessage = screen.queryByText('Please enter a valid amount greater than 0.');

    expect(errorMessage).not.toBeInTheDocument();
  });

  test('it should allow form to be submitted without email', async () => {
    const screen = render(<App />);

    const amountInput = screen.getByLabelText('Amount');
    const submitButton = screen.getByRole('button', { name: 'Buy' });

    await user.type(amountInput, '10');
    await user.click(submitButton);
  });

  test('it should validate email if provided', async () => {
    const screen = render(<App />);

    const amountInput = screen.getByLabelText('Amount');
    const emailInput = screen.getByLabelText('Email');
    const submitButton = screen.getByRole('button', { name: 'Buy' });

    await user.type(amountInput, '10');
    await user.type(emailInput, 'invalid-email');
    await user.click(submitButton);

    const errorMessage = screen.getByText('Please enter a valid email address.');
    expect(errorMessage).toBeInTheDocument();
  });

  test('it should clear email error when input changes', async () => {
    const screen = render(<App />);

    const amountInput = screen.getByLabelText('Amount');
    const emailInput = screen.getByLabelText('Email');
    const submitButton = screen.getByRole('button', { name: 'Buy' });

    await user.type(amountInput, '10');
    await user.type(emailInput, 'invalid-email');
    await user.click(submitButton);

    let errorMessage = screen.queryByText('Please enter a valid email address.');
    expect(errorMessage).toBeInTheDocument();

    await user.clear(emailInput);
    await user.type(emailInput, 'test@test.com');

    errorMessage = screen.queryByText('Please enter a valid email address.');
    expect(errorMessage).not.toBeInTheDocument();
  });
});

describe('admin auth and replay', () => {
  let user: UserEvent;
  const mockFetch = vi.fn();
  const samplePaymentsPage = {
    totalNumberOfPayments: 1,
    totalNumberOfPages: 1,
    currentPageNumber: 1,
    payments: [
      {
        id: 'pi_test_1',
        name: 'Coffee Lover',
        amount: 500,
        message: 'Great stream!',
        createdAtUnix: 1700000000000,
      },
    ],
  };

  beforeEach(() => {
    user = userEvent.setup();
    vi.stubGlobal('fetch', mockFetch);
    window.history.pushState({}, '', '/');
  });

  afterEach(() => {
    vi.unstubAllGlobals();
    mockFetch.mockReset();
    window.history.pushState({}, '', '/');
  });

  test('it should hide replay button and admin bar when unauthenticated', async () => {
    mockFetch.mockImplementation((url: URL | string) => {
      if (url.toString().endsWith('/auth/me')) {
        return Promise.resolve({ ok: false, status: 401 });
      }
      if (url.toString().endsWith('/payments')) {
        return Promise.resolve({ ok: true, json: () => Promise.resolve(samplePaymentsPage) });
      }
      return Promise.resolve({ ok: false, status: 404 });
    });

    const screen = render(<App />);

    expect(await screen.findByText('Coffee Lover')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Replay TTS' })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Logout' })).not.toBeInTheDocument();
  });

  test('it should hide replay button for authenticated non-admin users', async () => {
    mockFetch.mockImplementation((url: URL | string) => {
      if (url.toString().endsWith('/auth/me')) {
        return Promise.resolve({
          ok: true,
          json: () =>
            Promise.resolve({
              userId: 2,
              username: 'viewer',
              role: 'User',
              isAdmin: false,
            }),
        });
      }
      if (url.toString().endsWith('/payments')) {
        return Promise.resolve({ ok: true, json: () => Promise.resolve(samplePaymentsPage) });
      }
      return Promise.resolve({ ok: false, status: 404 });
    });

    const screen = render(<App />);

    expect(await screen.findByText('Coffee Lover')).toBeInTheDocument();
    expect(screen.getAllByText('@viewer')).toHaveLength(2);
    expect(screen.getByRole('button', { name: 'Logout' })).toBeInTheDocument();
    expect(screen.queryByText('Admin')).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Replay TTS' })).not.toBeInTheDocument();
  });

  test('it should allow admin users to replay TTS and log out', async () => {
    mockFetch.mockImplementation((url: URL | string, init?: RequestInit) => {
      if (url.toString().endsWith('/auth/me')) {
        return Promise.resolve({
          ok: true,
          json: () =>
            Promise.resolve({
              userId: 1,
              username: 'StevanFreeborn',
              role: 'Admin',
              isAdmin: true,
            }),
        });
      }
      if (url.toString().endsWith('/payments')) {
        return Promise.resolve({ ok: true, json: () => Promise.resolve(samplePaymentsPage) });
      }
      if (url.toString().endsWith('/payments/pi_test_1/replay') && init?.method === 'POST') {
        return Promise.resolve({ ok: true, status: 204 });
      }
      if (url.toString().endsWith('/auth/logout') && init?.method === 'POST') {
        return Promise.resolve({
          ok: true,
          json: () => Promise.resolve({ message: 'Logged out' }),
        });
      }
      return Promise.resolve({ ok: false, status: 404 });
    });

    const screen = render(<App />);

    const replayButton = await screen.findByRole('button', { name: 'Replay TTS' });
    expect(screen.getByText('Admin')).toBeInTheDocument();

    await user.click(replayButton);

    expect(await screen.findByText('Replayed!')).toBeInTheDocument();
    expect(mockFetch).toHaveBeenCalledWith('/payments/pi_test_1/replay', { method: 'POST' });

    await user.click(screen.getByRole('button', { name: 'Logout' }));

    await waitFor(() => {
      expect(screen.queryByRole('button', { name: 'Replay TTS' })).not.toBeInTheDocument();
    });
    expect(mockFetch).toHaveBeenCalledWith('/auth/logout', { method: 'POST' });
  });

  test('it should render GitHub login link on /login route', () => {
    window.history.pushState({}, '', '/login');
    mockFetch.mockResolvedValue({ ok: false, status: 401 });

    const screen = render(<App />);

    const loginLink = screen.getByRole('link', { name: 'Login with GitHub' });
    expect(loginLink).toBeInTheDocument();
    expect(loginLink).toHaveAttribute('href', '/auth/login');
  });

  test('it should show optional GitHub sign-in links when unauthenticated', async () => {
    mockFetch.mockImplementation((url: URL | string) => {
      if (url.toString().endsWith('/auth/me')) {
        return Promise.resolve({ ok: false, status: 401 });
      }
      if (url.toString().endsWith('/payments')) {
        return Promise.resolve({ ok: true, json: () => Promise.resolve(samplePaymentsPage) });
      }
      return Promise.resolve({ ok: false, status: 404 });
    });

    const screen = render(<App />);

    const headerSignIn = await screen.findByRole('link', { name: 'Sign in with GitHub' });
    expect(headerSignIn).toHaveAttribute('href', '/auth/login');

    const inlineSignIn = screen.getByRole('link', { name: 'or sign in with GitHub' });
    expect(inlineSignIn).toHaveAttribute('href', '/auth/login');
  });

  test('it should use authenticated GitHub persona on the donation form and render linked cards', async () => {
    const linkedPaymentsPage = {
      totalNumberOfPayments: 2,
      totalNumberOfPages: 1,
      currentPageNumber: 1,
      payments: [
        {
          id: 'pi_linked_1',
          name: 'octocat',
          amount: 1000,
          message: 'Linked donation!',
          createdAtUnix: 1700000001000,
          gitHubUsername: 'octocat',
        },
        {
          id: 'pi_guest_1',
          name: 'Guest User',
          amount: 500,
          message: 'Guest donation!',
          createdAtUnix: 1700000000000,
          gitHubUsername: null,
        },
      ],
    };

    mockFetch.mockImplementation((url: URL | string) => {
      if (url.toString().endsWith('/auth/me')) {
        return Promise.resolve({
          ok: true,
          json: () =>
            Promise.resolve({
              userId: 5,
              username: 'octocat',
              role: 'User',
              isAdmin: false,
            }),
        });
      }
      if (url.toString().endsWith('/payments')) {
        return Promise.resolve({ ok: true, json: () => Promise.resolve(linkedPaymentsPage) });
      }
      if (url.toString().endsWith('/payments/create-intent')) {
        return Promise.resolve({
          ok: true,
          json: () => Promise.resolve({ clientSecret: 'pi_secret_linked' }),
        });
      }
      return Promise.resolve({ ok: false, status: 404 });
    });

    const screen = render(<App />);

    expect(await screen.findByText('Donating as')).toBeInTheDocument();
    expect(screen.queryByLabelText('Name')).not.toBeInTheDocument();

    const donorLink = screen.getByRole('link', { name: '@octocat' });
    expect(donorLink).toHaveAttribute('href', 'https://github.com/octocat');
    const donorAvatar = screen.getByAltText("octocat's avatar");
    expect(donorAvatar).toHaveAttribute('src', 'https://github.com/octocat.png');
    expect(screen.getByText('Guest User')).toBeInTheDocument();

    await user.type(screen.getByLabelText('Amount'), '10');
    await user.click(screen.getByRole('button', { name: 'Buy' }));

    await waitFor(() => {
      expect(mockFetch).toHaveBeenCalledWith(
        expect.anything(),
        expect.objectContaining({
          method: 'POST',
          body: JSON.stringify({
            name: 'octocat',
            amount: 10,
            message: '',
            email: '',
          }),
        }),
      );
    });
  });
});
