# Courier Management System — User Manual

Welcome! This manual explains how to use the Courier Management System for each type of user. It is written for everyday users — no technical background required.

If you are setting up or hosting the system, see the [README](README.md) instead.

---

## Contents

1. [Introduction](#1-introduction)
2. [Signing in](#2-signing-in)
3. [Who does what — roles at a glance](#3-who-does-what--roles-at-a-glance)
4. [Customer guide](#4-customer-guide)
5. [Merchant guide](#5-merchant-guide)
6. [Delivery Agent (Rider) guide](#6-delivery-agent-rider-guide)
7. [Administrator guide](#7-administrator-guide)
8. [End-to-end example](#8-end-to-end-example-a-parcels-full-journey)
9. [Understanding statuses](#9-understanding-statuses)
10. [Frequently asked questions](#10-frequently-asked-questions)

---

## 1. Introduction

The Courier Management System manages the whole journey of a parcel:

**A merchant creates a parcel → requests a pickup → a rider collects it → an admin plans the delivery route → the rider delivers it (with OTP, signature and photo) → the customer sees it delivered.**

Everyone works from a web browser. What you see depends on your **role** (Customer, Merchant, Delivery Agent, or Administrator).

---

## 2. Signing in

1. Open the application URL in your browser.
2. Enter your **username or email** and **password**.
3. (Optional) tick **Remember me** to stay signed in.
4. Click **Sign in**.

**New here?**
- Customers can click **Create one** to register a personal account.
- Businesses can click **Register as a merchant**.
- Delivery Agent and Administrator accounts are created by an administrator.

**Forgot your password?** Click **Forgot password?** on the sign-in page and follow the steps.

**Signing out:** use the **Logout** button at the bottom of the left sidebar.

> **Demo mode:** if the system is running in demo mode, the sign-in page lists ready-to-use accounts (Admin, Customer, Merchant, Rider) with their passwords.

---

## 3. Who does what — roles at a glance

| You are a… | You mainly… |
|------------|-------------|
| **Customer** | Book deliveries, track parcels, keep an address book |
| **Merchant** | Create parcels, print labels, request pickups |
| **Delivery Agent (Rider)** | Collect pickups and deliver parcels on your route |
| **Administrator** | Oversee everything, assign riders, plan routes, manage users |

After signing in, your available features appear in the **left sidebar**.

---

## 4. Customer guide

### Your dashboard
Shows a welcome summary: number of orders, how many are in progress, delivered, total spent, a 7-day activity chart, your recent orders and saved addresses.

### Book a delivery
1. Sidebar → **My orders** → **Book delivery** (or **Book a delivery** on the dashboard).
2. Fill in the recipient's name and phone, and the delivery address.
   - Tip: choose a saved address from **Use a saved address** to auto-fill.
3. Enter what you're sending and the amount / cash-on-delivery (COD) if any.
4. Click **Book delivery**. Your order gets a unique **order number** and **tracking number**.

### View your orders
Sidebar → **My orders** lists everything you've booked, newest first, with status. Click the **view** (eye) icon to open an order's full details.

### Track a parcel
Use the **Tracking** feature to look up a parcel by its **tracking number** and see its current status.

### Manage your address book
Sidebar → **Address book**:
- **Add address** — save a delivery address with a label (Home, Office…), contact and location.
- **Edit** / **Delete** an address using the icon buttons on each card.
- **Set default** — mark one address as your default so it's pre-selected when booking.

---

## 5. Merchant guide

### Your dashboard
Sidebar → **Dashboard** shows your shipping activity — parcels created, in-transit, delivered, and trends.

### Create a parcel
1. Sidebar → **New parcel**.
2. Choose the **customer** (recipient), enter recipient/delivery details.
3. Optionally set a **category** (Documents, Electronics, Fragile…), weight and dimensions, COD, and delivery instructions.
4. Attach photos or documents (images or PDF, up to 5 MB each) if needed.
5. Click **Create**. The parcel gets a scannable **tracking number**.

### Bulk upload parcels
1. Sidebar → **Bulk upload**.
2. Download the **CSV template**, fill in one row per parcel, and save as `.csv` or `.xlsx`.
3. Upload the file. You'll see how many parcels were created and any per-row errors.

### View parcels & print labels
- Sidebar → **Parcels** lists your parcels with search and filters (by text, category, status).
- Open a parcel to see its details plus a **barcode** and **QR code**.
- Use the **Label** view to print a shipping label.

### Request a pickup
When you have parcels ready for collection:
1. Sidebar → **Request pickup**.
2. Confirm the pickup contact and address (pre-filled from your business profile), the number of parcels, and any notes for the rider.
3. Click **Submit request**. The pickup starts as **Requested**; an administrator will schedule and assign a rider.

### Track your pickups
- Sidebar → **Pickups** — your current pickup requests and their status.
- Use **History** for completed and cancelled pickups.
- You can **cancel** a pickup while it is still pending.

### Business profile
Sidebar → **Business profile** to update your business name, contact person, phone and address.

---

## 6. Delivery Agent (Rider) guide

Your job is to collect pickups and deliver parcels. Everything you need is under the **Rider** section of the sidebar.

### Your delivery route
Sidebar → **My deliveries** shows your assigned stops, in order, for a chosen day.
- Use the **calendar** (date picker) at the top to view a specific day, or **Show all**.
- Each stop shows the tracking number, recipient, address, COD to collect, and status. An **OTP ✓** badge appears once the recipient's code is verified.
- Click **Deliver** to start a delivery, or **Details** to see everything about it.

### Delivering a parcel (step by step)
Open a stop and click **Confirm delivery**. On the confirm screen:

1. **Verify the OTP.**
   - Click **Send OTP** — the recipient receives a 6-digit code (in demo mode the code is shown on screen).
   - Enter the code and click **Verify**. You must verify the OTP before you can confirm.
2. **Choose the delivery type.**
   - Leave unticked for a normal (full) delivery.
   - Tick **This is a partial delivery** if only some parcels are handed over, then enter how many were delivered out of the total.
3. **Capture the recipient's signature** by drawing in the signature box (use **Clear signature** to redo).
4. **Add a proof-of-delivery photo** (optional) — a picture of the handover or delivered parcel.
5. Add any **notes**, then click **Confirm delivery**.

The parcel becomes **Delivered** (or **Partially delivered**), and your signature and photo are saved as proof.

### Reporting a failed delivery
If you can't deliver:
1. Open the stop → **Report failure**.
2. Choose a **reason** (customer unavailable, wrong address, refused, phone unreachable, reschedule requested, damaged, other).
3. Add notes and, if known, a **reattempt date**.
4. Click **Record failed delivery**. The parcel is marked **Failed**; the attempt (and reason) is saved to its history.

### Pickups you're assigned
- Sidebar → **Assigned pickups** — pickups an admin has assigned to you.
- Open a pickup and **Confirm** it once you've collected the parcels.
- **Pickup history** shows your completed pickups.

---

## 7. Administrator guide

Administrators oversee the whole operation. All tools are under **Administration** in the sidebar.

### Dashboard
A system-wide overview with KPIs and trends.

### Users & customers
- **User management** — create and manage user accounts and roles (including delivery agents), activate/deactivate accounts.
- **Customers** — browse the customer directory.

### Parcel categories
**Parcel categories** — create and edit the categories merchants choose from (Documents, Electronics, Fragile…), and activate/deactivate them.

### Pickups
**Pickups** — see every pickup request across merchants. Open one to:
- **Schedule** it (set a date and time slot),
- **Assign a rider**,
- and track it through to completion. Cancel a pickup if needed.

### Deliveries
**Deliveries** is the delivery control centre.

- **Filter** the board by status, agent, assigned/unassigned, or route date.
- Open a delivery to **Assign a delivery agent**.
- **Plan route** (button top-right):
  1. Pick a **delivery agent** and a **route date**.
  2. Tick the deliveries to include and set their **stop order** (the “Seq” column).
  3. Click **Assign route**. Selected parcels become **Out for delivery**, get a delivery OTP, and appear on the rider's route in order.
- For a **failed** delivery, use **Schedule reattempt** to put it back out for delivery on a new date.
- Every delivery keeps an **attempt history** (who tried, when, outcome, reason) and shows the captured **signature** and **proof-of-delivery photos**.

### Activity logs
**Activity logs** — an audit trail of important actions (orders, pickups, deliveries, security events) with timestamps and IP addresses.

---

## 8. End-to-end example: a parcel's full journey

1. **Merchant** creates a parcel for a customer → it gets a tracking number.
2. **Merchant** requests a pickup for their ready parcels.
3. **Admin** schedules the pickup and assigns a **rider**.
4. **Rider** collects the parcels and **confirms** the pickup.
5. **Admin** opens **Deliveries → Plan route**, selects the parcels, orders the stops, and assigns them to a rider for a date. Parcels become **Out for delivery**.
6. **Rider** works the route: sends & verifies the **OTP**, captures the **signature** and a **photo**, and **confirms delivery** (or records a partial/failed attempt).
7. **Customer** sees the parcel as **Delivered** and can track it any time.

---

## 9. Understanding statuses

**Order / delivery statuses**

| Status | Meaning |
|--------|---------|
| Pending | Created, not yet processed |
| Confirmed | Accepted for delivery |
| Picked up | Collected from the sender |
| In transit | On its way |
| Out for delivery | On a rider's route today |
| Delivered | Handed to the recipient |
| Partially delivered | Only some parcels handed over |
| Failed | A delivery attempt did not succeed |
| Cancelled | Called off |
| Returned | Sent back |

**Pickup statuses**

| Status | Meaning |
|--------|---------|
| Requested | Merchant asked for a pickup |
| Scheduled | Admin set a date and time slot |
| Assigned | A rider has been assigned |
| Completed | Parcels were collected |
| Cancelled | Pickup called off |

---

## 10. Frequently asked questions

**I can't see a feature mentioned here.**
Features depend on your role. For example, only administrators can plan routes, and only riders see “My deliveries”. Check that you're signed in with the right account.

**Why do I need an OTP to deliver?**
The one-time code confirms the parcel reached the right recipient. Delivery can't be confirmed until the OTP is verified (when one has been issued).

**What's the difference between a full and partial delivery?**
A full delivery hands over everything. A **partial delivery** is used when only some of the parcels are accepted — you record how many of the total were delivered.

**A delivery failed. What happens next?**
The failure and its reason are saved to the parcel's history. An administrator can **schedule a reattempt**, which puts the parcel back on a route for another try.

**Can a customer change a delivery after booking?**
Customers manage their address book and can track parcels, but changes to an in-progress delivery are handled by the merchant or an administrator.

**My changes/data disappeared after a restart.**
In demo mode the system uses a temporary in-memory database that resets on every restart. For persistent data, the system must be configured to use a real database (see the README).

---

*Need setup, hosting, or configuration help? See the [README](README.md).*
