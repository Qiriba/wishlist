# Wishlist

A personal wishlist hosted on GitHub Pages, written in C# (Blazor WebAssembly).

* **Visitors** just see the items (image, name, price, link) and can sort and search.
* **You** (the owner) log in once in your browser with a GitHub token, and then get "Add" and "Remove" buttons.
  Every change is saved as a commit to `wwwroot/data/wishlist.json`, and GitHub Actions republishes the site (about a minute).

There is no server and no database: the list is simply the JSON file in this repository.

## One-time setup

### 1. Git identity (once per computer)

```
git config --global user.name "Your Name"
git config --global user.email "you@example.com"
```

### 2. Create the repository on GitHub

1. On github.com click **New repository**, name it e.g. `wishlist`, make it **Public** (free GitHub Pages needs a public repo), and do **not** add a README.
2. In this folder (`D:\code\wishlist`):

```
git init -b main
git add .
git commit -m "Initial wishlist"
git remote add origin https://github.com/YOUR-USER/wishlist.git
git push -u origin main
```

### 3. Turn on GitHub Pages

Repository **Settings → Pages → Build and deployment → Source: GitHub Actions**.
The workflow in `.github/workflows/deploy.yml` then builds and publishes on every push.
Your site will be at `https://YOUR-USER.github.io/wishlist/`.

### 4. Create an access token (for adding/removing)

1. GitHub → **Settings → Developer settings → Personal access tokens → Fine-grained tokens → Generate new token**.
2. Repository access: **Only select repositories** → your wishlist repo.
3. Permissions → Repository permissions → **Contents: Read and write**.
4. Copy the token.

### 5. Log in on the site

Open the site, scroll to the bottom, click **Owner login**, paste the token and click **Connect**.
Repo and branch are filled in automatically. The token is stored only in that browser (localStorage) and is never committed.
Use "Leave owner mode" to forget it again.

## Using it

* **Add:** paste the product link and click **Auto-fill** to try to read name, image and price from the page. Many shops block this, so you can always type or paste everything by hand (for the image: right-click the product picture → *Copy image address*).
* **Remove:** click **Remove** on a card.
* **Sort / search:** newest, oldest, price, name, plus a search box.

## Run locally (optional)

Needs the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```
dotnet run
```

Locally the site reads `wwwroot/data/wishlist.json`. For owner mode on `localhost`, enter `YOUR-USER/wishlist` as the repository by hand.
You can also just edit `wwwroot/data/wishlist.json` directly and push.

## JSON format

```json
{
  "items": [
    {
      "id": "any-unique-text",
      "name": "Headphones",
      "url": "https://example.com/product",
      "imageUrl": "https://example.com/image.jpg",
      "price": 129.99,
      "currency": "EUR",
      "addedAt": "2026-11-29T10:00:00Z"
    }
  ]
}
```

## Good to know

* Images are linked from the shop's own server (hot-linked). If a shop blocks that, the card shows a 🎁 placeholder; paste a different image address.
* Auto-fill uses free public CORS proxies (allorigins.win / corsproxy.io) because browsers can't read other sites directly. Only the product link is sent to them.
* Anyone could read the token if they had access to your browser profile, so use a fine-grained token limited to this one repo.
