import { expect, test } from '@playwright/test';

test('an anonymous visitor is sent to sign in', async ({ page }) => {
  await page.goto('/returns');
  await expect(page).toHaveURL(/sign-in/);
  await expect(page.getByRole('heading', { name: 'Sign in' })).toBeVisible();
});
