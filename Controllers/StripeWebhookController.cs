using ScalaPharmacy.Models;
using Stripe;
using Stripe.Checkout;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;

namespace ScalaPharmacy.Controllers
{
    public class StripeWebhookController : Controller
    {
        private readonly ApplicationDbContext _context = new ApplicationDbContext();

        [HttpPost]
        public async Task<ActionResult> Index()
        {
            var json = new StreamReader(Request.InputStream).ReadToEnd();

            var stripeEvent = EventUtility.ConstructEvent(
                json,
                Request.Headers["Stripe-Signature"],
                ConfigurationManager.AppSettings["StripeWebhookSecret"]
            );

            if (stripeEvent.Type == "checkout.session.completed")
            {
                var session = stripeEvent.Data.Object as Session;

                var orderId = int.Parse(session.Metadata["orderId"]);
                var order = await _context.Orders.FindAsync(orderId);

                if (order != null && order.Status != OrderStatus.Paid)
                {
                    order.Status = OrderStatus.Paid;
                    order.PaymentMethod = "Stripe";
                    order.PaymentTransactionId = session.PaymentIntentId;
                    order.FulfilledDate = DateTime.Now;

                    await _context.SaveChangesAsync();
                }
            }

            return new HttpStatusCodeResult(200);
        }
    }
}