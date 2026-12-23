export default function Login() {
  return (
    <section className='login-container'>
      <h2>Admin Login</h2>
      <p>Sign in with GitHub to access admin controls.</p>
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
