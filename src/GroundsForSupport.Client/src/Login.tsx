export default function Login() {
  return (
    <section className='login-container'>
      <h2>Sign in with GitHub</h2>
      <p>Sign in with GitHub to link your profile to new donations or access admin controls.</p>
      <a
        href='/auth/login'
        className='login-button'
      >
        Login with GitHub
      </a>
      <a
        href='/'
        className='return-home-link'
      >
        Return Home
      </a>
    </section>
  );
}
